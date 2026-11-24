namespace CodeSoupCafe.Maui.AgentUI.Hosting;

using CodeSoupCafe.A2UI.Core.Actions;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.A2UI.Core.Surfaces;
using CodeSoupCafe.Maui.AgentUI.Catalog;
using Microsoft.Extensions.Logging;

/// <summary>Builds and updates the view tree of one surface from its flat component map (Composite). Changes from any thread join one main-thread flush.</summary>
public sealed class SurfaceRenderer : IDisposable
{
  private readonly A2UISession session;
  private readonly IDispatcher? dispatcher;
  private readonly object sync = new();
  private readonly Dictionary<string, RenderedComponent> rendered = new(StringComparer.Ordinal);
  private readonly HashSet<string> changedComponentIds = new(StringComparer.Ordinal);
  private readonly HashSet<string> changedKeys = new(StringComparer.Ordinal);
  private readonly HashSet<string> changedSaveStateKeys = new(StringComparer.Ordinal);
  private readonly HashSet<string> renderPath = new(StringComparer.Ordinal);
  private readonly HashSet<string> reportedErrors = new(StringComparer.Ordinal);
  private readonly IDisposable dataVersionWatch;
  private RenderedComponent? root;
  private int dataVersion;
  private bool isFlushPending;
  private bool isDisposed;

  /// <summary>A null dispatcher flushes at once on the calling thread. Tests use that.</summary>
  public SurfaceRenderer(A2UISession session, Surface surface, IDispatcher? dispatcher, ILogger logger)
  {
    this.session = session;
    this.dispatcher = dispatcher;
    Surface = surface;
    Logger = logger;

    // The root path hears every patch, so a render can tell that the data moved while it read.
    dataVersionWatch = surface.DataModel.Subscribe(string.Empty, _ => Interlocked.Increment(ref dataVersion));
    surface.ComponentsChanged += OnComponentsChanged;
    surface.ReadOnlyChanged += OnReadOnlyChanged;
    surface.SaveStateChanged += OnSaveStateChanged;
    RequestFlush();
  }

  /// <summary>Raised on the main thread when the root view appears or is replaced.</summary>
  public event EventHandler? RootChanged;

  public Surface Surface { get; }

  public View? RootView => root?.View;

  internal ILogger Logger { get; }

  internal DynamicValueResolver Resolver => session.Processor.Resolver;

  internal ActionBuilder Actions => session.Processor.Actions;

  /// <summary>The rendered instances by key, for tests.</summary>
  internal IReadOnlyDictionary<string, View> RenderedViews => rendered.ToDictionary(entry => entry.Key, entry => entry.Value.View, StringComparer.Ordinal);

  public void Dispose()
  {
    if (isDisposed)
    {
      return;
    }

    isDisposed = true;
    Surface.ComponentsChanged -= OnComponentsChanged;
    Surface.ReadOnlyChanged -= OnReadOnlyChanged;
    Surface.SaveStateChanged -= OnSaveStateChanged;
    dataVersionWatch.Dispose();
    foreach (var entry in rendered.Values)
    {
      entry.DisposeSubscriptions();
    }

    rendered.Clear();
    root = null;
  }

  internal void Send(RendererToAgentEnvelope message) => _ = SendAsync(message);

  // A protocol fault goes to the agent once; any other fault is logged.
  internal async Task HandleActionAsync(ComponentNode node, PreparedAction action)
  {
    try
    {
      await session.ActionHandler.HandleAsync(new ActionRequest(Surface, node, action), CancellationToken.None);
    }
    catch (A2UIProtocolException exception)
    {
      ReportError(exception.Code, $"Component '{node.Id}': {exception.Message}");
    }
    catch (Exception exception)
    {
      Logger.LogError(exception, "[A2UI] The action of {ComponentId} failed", node.Id);
    }
  }

  /// <summary>Sends an error to the agent once per distinct message, so a bad component does not flood the stream.</summary>
  internal void ReportError(string code, string message)
  {
    lock (sync)
    {
      if (!reportedErrors.Add(code + message))
      {
        return;
      }
    }

    Logger.LogWarning("[A2UI] {Code} on {SurfaceId}: {Message}", code, Surface.SurfaceId, message);
    Send(RendererToAgentEnvelope.ForError(code, message, Surface.SurfaceId));
  }

  // Reuses the view for the same key and type; otherwise disposes the old one and creates a new one.
  internal ComponentChild RenderChild(ComponentContext? parent, ResolvedChild child)
  {
    if (renderPath.Contains(child.Key))
    {
      ReportError(A2UIErrorCodes.ValidationFailed, $"Component '{child.ComponentId}' contains itself.");
      return new ComponentChild(PlaceholderView.Create(), null);
    }

    parent?.AddChildKey(child.Key);
    if (rendered.TryGetValue(child.Key, out var existing))
    {
      // A child that moved to a new parent belongs to that parent from now on.
      existing.ParentKey = parent?.Key;
      if (child.Node is null && existing.IsPlaceholder)
      {
        return new ComponentChild(existing.View, null);
      }

      if (child.Node is not null && !existing.IsPlaceholder && IsSameType(existing.Context.Node, child.Node))
      {
        return new ComponentChild(existing.View, existing.Context.Node);
      }

      DisposeEntry(child.Key);
    }

    var entry = CreateEntry(child, parent);
    rendered[child.Key] = entry;
    return new ComponentChild(entry.View, entry.IsPlaceholder ? null : entry.Context.Node);
  }

  private RenderedComponent CreateEntry(ResolvedChild child, ComponentContext? parent)
  {
    var depth = parent is null ? 0 : parent.Depth + 1;
    if (child.Node is not { } node)
    {
      return RenderedComponent.Placeholder(child.ComponentId, parent?.Key, PlaceholderContext(child, depth));
    }

    var catalogId = Surface.CatalogOf(node);
    if (!session.Registry.TryGet(catalogId, node.Component, out var adapter))
    {
      ReportError(A2UIErrorCodes.ValidationFailed, $"Catalog '{catalogId}' has no component '{node.Component}' (id '{node.Id}').");
      return RenderedComponent.Placeholder(child.ComponentId, parent?.Key, PlaceholderContext(child, depth));
    }

    var context = new ComponentContext(this, child.Key, node, child.Scope, depth);
    var entry = new RenderedComponent(child.ComponentId, parent?.Key, adapter, context, PlaceholderView.Create());
    rendered[child.Key] = entry;
    entry.IsFailed = !Render(entry, () =>
    {
      entry.View = adapter.Create(context);
      ApplyChecks(entry);
      ApplyReadOnly(entry);
      ApplySaveState(entry);
    });
    return entry;
  }

  private void ApplyReadOnly(RenderedComponent entry)
  {
    if (entry.View is IEditableView editable)
    {
      editable.ShowReadOnly(Surface.IsReadOnly);
    }
  }

  private void ApplySaveState(RenderedComponent entry)
  {
    if (entry.View is ISaveStateView saveStateView)
    {
      saveStateView.ShowSaveState(Surface.SaveStateOf(entry.Context.Key));
    }
  }

  // Runs inside the render, so the paths the checks read are subscribed like any other binding.
  private void ApplyChecks(RenderedComponent entry)
  {
    if (entry.View is ICheckableView checkable)
    {
      checkable.ShowChecks(entry.Context.Checks());
    }
    else if (entry.Context.Node[A2UIConstants.ChecksProperty] is not null && !entry.HasWarnedAboutChecks)
    {
      entry.HasWarnedAboutChecks = true;
      Logger.LogWarning("[A2UI] {Component} '{ComponentId}' has @checks, but its view does not implement ICheckableView", entry.Context.Node.Component, entry.ComponentId);
    }
  }

  private ComponentContext PlaceholderContext(ResolvedChild child, int depth) =>
    new(this, child.Key, new ComponentNode(child.ComponentId, string.Empty, null, []), child.Scope, depth);

  // Collects the paths and child keys of one Create or Update, then drops children that are gone and subscribes to what was read.
  private bool Render(RenderedComponent entry, Action render)
  {
    var context = entry.Context;
    var previousChildren = context.ChildKeys.ToArray();
    var dataVersionBefore = Volatile.Read(ref dataVersion);
    var succeeded = true;
    context.BeginRender();
    context.IsApplyingModel = true;
    renderPath.Add(context.Key);
    try
    {
      render();
    }
    catch (Exception exception)
    {
      succeeded = false;
      Logger.LogError(exception, "[A2UI] Adapter {Adapter} failed for {ComponentId}", entry.Adapter?.ComponentName, entry.ComponentId);
      ReportError(A2UIErrorCodes.ExecutionError, $"The renderer failed to draw component '{entry.ComponentId}': {exception.Message}");
    }
    finally
    {
      renderPath.Remove(context.Key);
      context.IsApplyingModel = false;
    }

    foreach (var removed in previousChildren.Except(context.ChildKeys, StringComparer.Ordinal))
    {
      DisposeChildOf(context.Key, removed);
    }

    // The new subscriptions start before the old ones stop, so no patch falls between them.
    var previousSubscriptions = entry.Subscriptions.ToArray();
    entry.Subscriptions.Clear();
    foreach (var path in context.ReadPaths.Distinct(StringComparer.Ordinal))
    {
      var key = context.Key;
      entry.Subscriptions.Add(Surface.DataModel.Subscribe(path, _ => MarkKey(key)));
    }

    foreach (var subscription in previousSubscriptions)
    {
      subscription.Dispose();
    }

    // A patch that landed after a read but before its subscription draws on the next flush.
    if (Volatile.Read(ref dataVersion) != dataVersionBefore)
    {
      MarkKey(context.Key);
    }

    return succeeded;
  }

  // A parent disposes only the children it still owns; a child that moved belongs to its new parent.
  private void DisposeChildOf(string parentKey, string childKey)
  {
    if (rendered.TryGetValue(childKey, out var child) && child.ParentKey == parentKey)
    {
      DisposeEntry(childKey);
    }
  }

  private void DisposeEntry(string key)
  {
    if (!rendered.Remove(key, out var entry))
    {
      return;
    }

    entry.DisposeSubscriptions();
    foreach (var child in entry.Context.ChildKeys)
    {
      DisposeChildOf(key, child);
    }
  }

  private static bool IsSameType(ComponentNode current, ComponentNode next) =>
    current.Component == next.Component && current.CatalogId == next.CatalogId;

  private void OnComponentsChanged(object? sender, ComponentsChangedEventArgs e) => MarkComponents(e.ComponentIds);

  // A read-only change draws every component again, as if each one changed.
  private void OnReadOnlyChanged(object? sender, EventArgs e) => MarkComponents(Surface.ComponentIds);

  // A save state change only shows the new state; the component is not drawn again.
  private void OnSaveStateChanged(object? sender, SaveStateChangedEventArgs e)
  {
    lock (sync)
    {
      changedSaveStateKeys.UnionWith(e.EditorKeys);
    }

    RequestFlush();
  }

  private void MarkComponents(IEnumerable<string> componentIds)
  {
    lock (sync)
    {
      changedComponentIds.UnionWith(componentIds);
    }

    RequestFlush();
  }

  /// <summary>Draws one rendered instance again on the next flush, from the current node and data.</summary>
  internal void MarkKey(string key)
  {
    lock (sync)
    {
      changedKeys.Add(key);
    }

    RequestFlush();
  }

  // A change while a flush is pending joins that flush: at most one redraw per main-thread turn.
  private void RequestFlush()
  {
    lock (sync)
    {
      if (isFlushPending)
      {
        return;
      }

      isFlushPending = true;
    }

    if (dispatcher is null)
    {
      Flush();
    }
    else
    {
      dispatcher.Dispatch(Flush);
    }
  }

  private void Flush()
  {
    string[] componentIds;
    string[] keys;
    string[] saveStateKeys;
    lock (sync)
    {
      componentIds = changedComponentIds.ToArray();
      keys = changedKeys.ToArray();
      saveStateKeys = changedSaveStateKeys.ToArray();
      changedComponentIds.Clear();
      changedKeys.Clear();
      changedSaveStateKeys.Clear();
      isFlushPending = false;
    }

    if (isDisposed)
    {
      return;
    }

    foreach (var key in saveStateKeys)
    {
      if (rendered.TryGetValue(key, out var entry))
      {
        ApplySaveState(entry);
      }
    }

    if (root is null)
    {
      BuildRoot();
      return;
    }

    var dirty = new HashSet<RenderedComponent>();
    var changed = componentIds.ToHashSet(StringComparer.Ordinal);
    foreach (var entry in rendered.Values.Where(entry => changed.Contains(entry.ComponentId)).ToArray())
    {
      var replaced = entry.IsPlaceholder || (Surface.TryGetComponent(entry.ComponentId, out var node) && !IsSameType(entry.Context.Node, node));
      if (!replaced)
      {
        dirty.Add(entry);
      }
      else if (entry.ParentKey is { } parentKey && rendered.TryGetValue(parentKey, out var parent))
      {
        dirty.Add(parent);
      }
      else if (ReferenceEquals(entry, root))
      {
        RebuildRoot();
        return;
      }
    }

    foreach (var key in keys)
    {
      if (rendered.TryGetValue(key, out var entry))
      {
        dirty.Add(entry);
      }
    }

    // Parents first: a parent update can replace or drop a dirty child.
    foreach (var entry in dirty.OrderBy(entry => entry.Context.Depth))
    {
      if (rendered.TryGetValue(entry.Context.Key, out var current) && ReferenceEquals(current, entry))
      {
        Update(entry);
      }
    }
  }

  private void Update(RenderedComponent entry)
  {
    if (entry.IsFailed || entry.Adapter is not { } adapter || !Surface.TryGetComponent(entry.ComponentId, out var node))
    {
      return;
    }

    entry.Context.Node = node;
    Render(entry, () =>
    {
      adapter.Update(entry.View, entry.Context);
      ApplyChecks(entry);
      ApplyReadOnly(entry);
      ApplySaveState(entry);
    });
  }

  private void BuildRoot()
  {
    if (Surface.Root is not { } rootNode)
    {
      return;
    }

    var child = new ResolvedChild(A2UIConstants.RootComponentId, rootNode, BindingScope.Root);
    RenderChild(null, child);
    root = rendered[child.Key];
    RootChanged?.Invoke(this, EventArgs.Empty);
  }

  private void RebuildRoot()
  {
    if (root is not null)
    {
      DisposeEntry(root.Context.Key);
      root = null;
    }

    BuildRoot();
  }

  private async Task SendAsync(RendererToAgentEnvelope message)
  {
    try
    {
      await session.SendAsync(message, CancellationToken.None);
    }
    catch (Exception exception)
    {
      Logger.LogError(exception, "[A2UI] Failed to send a message for {SurfaceId}", Surface.SurfaceId);
    }
  }

  private sealed class RenderedComponent(string componentId, string? parentKey, IComponentAdapter? adapter, ComponentContext context, View view)
  {
    public string ComponentId { get; } = componentId;

    public string? ParentKey { get; set; } = parentKey;

    public IComponentAdapter? Adapter { get; } = adapter;

    public ComponentContext Context { get; } = context;

    public View View { get; set; } = view;

    /// <summary>The missing ICheckableView warning was logged once for this entry.</summary>
    public bool HasWarnedAboutChecks { get; set; }

    /// <summary>Create threw. The entry draws a placeholder and is created again when its component changes.</summary>
    public bool IsFailed { get; set; }

    public bool IsPlaceholder => Adapter is null || IsFailed;

    public List<IDisposable> Subscriptions { get; } = [];

    public static RenderedComponent Placeholder(string componentId, string? parentKey, ComponentContext context) =>
      new(componentId, parentKey, null, context, PlaceholderView.Create());

    public void DisposeSubscriptions()
    {
      foreach (var subscription in Subscriptions)
      {
        subscription.Dispose();
      }

      Subscriptions.Clear();
    }
  }
}
