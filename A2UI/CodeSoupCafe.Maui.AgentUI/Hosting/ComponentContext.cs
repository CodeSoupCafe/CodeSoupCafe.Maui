namespace CodeSoupCafe.Maui.AgentUI.Hosting;

using System.Globalization;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.A2UI.Core.Surfaces;
using Microsoft.Extensions.Logging;

/// <summary>A rendered child: its view, and its node when it is not a placeholder.</summary>
public sealed record ComponentChild(View View, ComponentNode? Node)
{
  private const string WeightProperty = "weight";

  /// <summary>The flex-grow weight inside a Row or Column, or null.</summary>
  public double? Weight => Node?[WeightProperty] is JsonValue value && value.TryGetValue<double>(out var weight) ? weight : null;
}

/// <summary>One entry of a data array that a component draws itself, such as one card of a CardStrip. Relative paths read that entry.</summary>
public sealed class ComponentItem
{
  private readonly ComponentContext owner;
  private readonly BindingScope scope;

  internal ComponentItem(ComponentContext owner, BindingScope scope)
  {
    this.owner = owner;
    this.scope = scope;
  }

  /// <summary>The property's dynamic string, resolved for this entry.</summary>
  public string? String(string propertyName) => owner.ResolveString(owner.Node[propertyName], scope);

  /// <summary>Runs the property's action for this entry, through the same gate and read-only rule as ComponentContext.RunAction.</summary>
  public void RunAction(string propertyName) => owner.RunAction(propertyName, scope, gestureContext: null);
}

/// <summary>What an adapter sees for one rendered component. It lives as long as the view, so event handlers read the latest node.</summary>
public sealed class ComponentContext
{
  private readonly SurfaceRenderer renderer;
  private List<string> readPaths = [];
  private HashSet<string> childKeys = new(StringComparer.Ordinal);

  internal ComponentContext(SurfaceRenderer renderer, string key, ComponentNode node, BindingScope scope, int depth)
  {
    this.renderer = renderer;
    Key = key;
    Node = node;
    Scope = scope;
    Depth = depth;
  }

  /// <summary>Unique per rendered instance: the component id, plus the item path inside a template.</summary>
  public string Key { get; }

  public ComponentNode Node { get; internal set; }

  public BindingScope Scope { get; }

  public Surface Surface => renderer.Surface;

  public ILogger Logger => renderer.Logger;

  internal int Depth { get; }

  /// <summary>True while the host applies the model to the view. Control events raised by that are not user input.</summary>
  internal bool IsApplyingModel { get; set; }

  internal IReadOnlyList<string> ReadPaths => readPaths;

  internal IReadOnlyCollection<string> ChildKeys => childKeys;

  /// <summary>Resolves a dynamic value. A bad expression is reported to the agent and resolves to null.</summary>
  public JsonNode? Resolve(JsonNode? value) => Guard(() => renderer.Resolver.Resolve(value, Resolution()), null);

  public string? ResolveString(JsonNode? value) => Guard(() => renderer.Resolver.ResolveString(value, Resolution()), null);

  public string? String(string propertyName) => ResolveString(Node[propertyName]);

  public double? Number(string propertyName) => Guard(() => renderer.Resolver.ResolveNumber(Node[propertyName], Resolution()), null);

  public bool Boolean(string propertyName, bool defaultValue = false) =>
    Node[propertyName] is null ? defaultValue : Guard(() => renderer.Resolver.ResolveBoolean(Node[propertyName], Resolution()), defaultValue);

  public IReadOnlyList<string> StringList(string propertyName) => Guard(() => renderer.Resolver.ResolveStringList(Node[propertyName], Resolution()), []);

  /// <summary>The component's @checks. Checks that cannot run count as failed, so a gated button stays disabled.</summary>
  public CheckOutcome Checks() =>
    Guard(() => CheckEvaluator.Evaluate(renderer.Resolver, Node[A2UIConstants.ChecksProperty], Resolution()), CheckOutcome.Unavailable);

  /// <summary>A plain string property that is never bound, such as an enum variant.</summary>
  public string? Literal(string propertyName) => Node[propertyName] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

  /// <summary>A plain number property that is never bound, such as a slider limit.</summary>
  public double? LiteralNumber(string propertyName) =>
    Node[propertyName] is JsonValue value && double.TryParse(value.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;

  /// <summary>Renders the single child that the property names, or null when the property is missing.</summary>
  public ComponentChild? Child(string propertyName) => ChildOf(Node[propertyName]);

  /// <summary>Renders a child reference held anywhere in the node, such as a tab's child.</summary>
  public ComponentChild? ChildOf(JsonNode? componentId)
  {
    var resolved = Guard(() => renderer.Resolver.ResolveSingleChild(componentId, Resolution()), null);
    return resolved is null ? null : renderer.RenderChild(this, resolved);
  }

  /// <summary>Renders a ChildList: a static id list or a template over a data array.</summary>
  public IReadOnlyList<ComponentChild> Children(string propertyName)
  {
    var resolved = Guard(() => renderer.Resolver.ResolveChildren(Node[propertyName], Resolution()), []);
    return resolved.Select(child => renderer.RenderChild(this, child)).ToArray();
  }

  /// <summary>One item for each entry of the data array that the property binds, so a relative path in another property reads that entry. None when the property binds no array.</summary>
  public IReadOnlyList<ComponentItem> Items(string propertyName)
  {
    if (BoundPath(propertyName) is not { } path || Resolve(Node[propertyName]) is not JsonArray entries)
    {
      return [];
    }

    var arrayPath = Scope.Resolve(path);
    return Enumerable.Range(0, entries.Count).Select(index => new ComponentItem(this, Scope.ForItem(arrayPath, index))).ToArray();
  }

  internal string? ResolveString(JsonNode? value, BindingScope scope) =>
    Guard(() => renderer.Resolver.ResolveString(value, new ResolutionContext(Surface, scope, ReadPaths: readPaths)), null);

  /// <summary>Writes user input to the data path that the property binds. A literal property has no path, so the input stays in the view. A read-only surface keeps its value, and the component draws that value again.</summary>
  public void Write(string propertyName, JsonNode? value) => Write(propertyName, value, isViewState: false);

  /// <summary>Writes view state, such as a canvas viewport, the same way as Write. An app saves it but does not report it as the user's data.</summary>
  public void WriteViewState(string propertyName, JsonNode? value) => Write(propertyName, value, isViewState: true);

  private void Write(string propertyName, JsonNode? value, bool isViewState)
  {
    if (IsApplyingModel || BoundPath(propertyName) is not { } path)
    {
      return;
    }

    if (Surface.IsReadOnly)
    {
      renderer.MarkKey(Key);
      return;
    }

    Guard(() =>
    {
      Surface.WriteUserValue(Scope.Resolve(path), value, Key, isViewState);
      return true;
    }, false);
  }

  /// <summary>Tells the surface the user finished editing the property's bound value. The surface raises ValueCommitted only when the value changed. A read-only surface commits nothing.</summary>
  public void Commit(string propertyName)
  {
    if (IsApplyingModel || Surface.IsReadOnly || BoundPath(propertyName) is not { } path)
    {
      return;
    }

    Guard(() => Surface.Commit(Scope.Resolve(path), Node.Id), false);
  }

  /// <summary>Resolves the action in the property now, then hands it to the session's action chain (gate, then run or send).</summary>
  public void RunAction(string propertyName) => RunAction(propertyName, gestureContext: null);

  /// <summary>True when the property holds an action that only views, such as openUrl, so it runs on a read-only surface.</summary>
  public bool IsViewingAction(string propertyName) => Node[propertyName] is JsonObject action && renderer.Actions.IsViewing(Surface, action);

  /// <summary>Runs the action as RunAction does. An event action also carries the gesture's values in its context; a key the agent set keeps the agent's value.</summary>
  public void RunAction(string propertyName, IReadOnlyDictionary<string, JsonNode?>? gestureContext) => RunAction(propertyName, Scope, gestureContext);

  internal void RunAction(string propertyName, BindingScope scope, IReadOnlyDictionary<string, JsonNode?>? gestureContext)
  {
    if (IsApplyingModel || Node[propertyName] is not JsonObject action)
    {
      return;
    }

    // A read-only surface runs only viewing functions; an event or any other function would change something.
    if (Surface.IsReadOnly && !renderer.Actions.IsViewing(Surface, action))
    {
      Logger.LogDebug("[A2UI] The read-only surface {SurfaceId} did not run the action of {ComponentId}", Surface.SurfaceId, Node.Id);
      return;
    }

    if (Guard(() => renderer.Actions.Prepare(Surface, Node.Id, action, scope), null) is not { } prepared)
    {
      return;
    }

    if (gestureContext is not null && prepared.Message?.Action?.Context is { } eventContext)
    {
      foreach (var (key, value) in gestureContext)
      {
        if (!eventContext.ContainsKey(key))
        {
          eventContext[key] = value?.DeepClone();
        }
      }
    }

    _ = renderer.HandleActionAsync(Node, prepared);
  }

  /// <summary>Sends an error about this component to the agent, once per distinct message, such as a bad item an adapter skips.</summary>
  public void ReportError(string code, string message) => renderer.ReportError(code, $"Component '{Node.Id}': {message}");

  internal void BeginRender()
  {
    readPaths = [];
    childKeys = new HashSet<string>(StringComparer.Ordinal);
  }

  internal void AddChildKey(string key) => childKeys.Add(key);

  private ResolutionContext Resolution() => new(Surface, Scope, ReadPaths: readPaths);

  // A literal property has no path.
  private string? BoundPath(string propertyName) =>
    Node[propertyName] is JsonObject binding && binding[A2UIConstants.PathDirective] is JsonValue pathValue && pathValue.TryGetValue<string>(out var path) ? path : null;

  private T Guard<T>(Func<T> resolve, T failed)
  {
    try
    {
      return resolve();
    }
    catch (A2UIProtocolException exception)
    {
      renderer.ReportError(exception.Code, $"Component '{Node.Id}': {exception.Message}");
      return failed;
    }
  }
}
