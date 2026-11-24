namespace CodeSoupCafe.A2UI.Core.Surfaces;

using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Data;
using CodeSoupCafe.A2UI.Core.Protocol;

/// <summary>The component ids an update touched.</summary>
public sealed class ComponentsChangedEventArgs(IReadOnlyList<string> componentIds) : EventArgs
{
  public IReadOnlyList<string> ComponentIds { get; } = componentIds;
}

/// <summary>One finished user edit: the data path, its new value, and the component that made it.</summary>
public sealed class ValueCommittedEventArgs(string surfaceId, string path, string componentId, JsonNode? value) : EventArgs
{
  public string SurfaceId { get; } = surfaceId;

  public string Path { get; } = path;

  public string ComponentId { get; } = componentId;

  public JsonNode? Value { get; } = value;
}

/// <summary>One user edit, raised for each key press, tap, or drag step. EditorKey names the rendered instance that made it.</summary>
public sealed class UserValueWrittenEventArgs(string surfaceId, string path, string? editorKey, bool isViewState) : EventArgs
{
  public string SurfaceId { get; } = surfaceId;

  public string Path { get; } = path;

  public string? EditorKey { get; } = editorKey;

  /// <summary>True for view state, such as a canvas viewport. An app saves it but does not report it as the user's data.</summary>
  public bool IsViewState { get; } = isViewState;
}

/// <summary>The save state of a user's edit, shown under the control that made it.</summary>
public enum SurfaceSaveState
{
  None = 0,
  Saving = 1,
  Saved = 2,
  NotSaved = 3,
}

/// <summary>The rendered instances whose save state changed, and the new state.</summary>
public sealed class SaveStateChangedEventArgs(IReadOnlyList<string> editorKeys, SurfaceSaveState state) : EventArgs
{
  public IReadOnlyList<string> EditorKeys { get; } = editorKeys;

  public SurfaceSaveState State { get; } = state;
}

/// <summary>One surface: a component map and a data model. Components that arrive before root are kept and draw once root exists.</summary>
public sealed class Surface(string surfaceId, string? catalogId, bool sendDataModel, JsonObject? metadata)
{
  private readonly ConcurrentDictionary<string, ComponentNode> components = new(StringComparer.Ordinal);
  private readonly object editSync = new();

  // Each path the user changed and has not committed, with its value before the first change.
  private readonly Dictionary<string, JsonNode?> pendingEdits = new(StringComparer.Ordinal);
  private readonly Dictionary<string, SurfaceSaveState> saveStates = new(StringComparer.Ordinal);
  private bool isReadOnly;

  public string SurfaceId { get; } = surfaceId;

  /// <summary>The default catalog of the surface. The basic catalog when the agent named none.</summary>
  public string CatalogId { get; } = catalogId ?? A2UIConstants.BasicCatalogId;

  public bool SendDataModel { get; } = sendDataModel;

  public JsonObject? Metadata { get; } = metadata;

  public DataModel DataModel { get; } = new();

  public event EventHandler<ComponentsChangedEventArgs>? ComponentsChanged;

  /// <summary>Raised once when the user finishes an edit that changed a bound value, such as Enter in a text field or a slider release.</summary>
  public event EventHandler<ValueCommittedEventArgs>? ValueCommitted;

  /// <summary>Raised after each user edit, before its commit.</summary>
  public event EventHandler<UserValueWrittenEventArgs>? UserValueWritten;

  /// <summary>Raised when the save state of edited instances changes, on the thread that set it.</summary>
  public event EventHandler<SaveStateChangedEventArgs>? SaveStateChanged;

  /// <summary>Raised when IsReadOnly changes, on the thread that set it.</summary>
  public event EventHandler? ReadOnlyChanged;

  /// <summary>Set by the host only; no A2UI message sets it, so an agent cannot unlock a surface. It is not in the snapshot.</summary>
  public bool IsReadOnly
  {
    get => Volatile.Read(ref isReadOnly);
    set
    {
      lock (editSync)
      {
        if (isReadOnly == value)
        {
          return;
        }

        Volatile.Write(ref isReadOnly, value);
      }

      ReadOnlyChanged?.Invoke(this, EventArgs.Empty);
    }
  }

  /// <summary>Null until the agent sends the root component.</summary>
  public ComponentNode? Root => TryGetComponent(A2UIConstants.RootComponentId, out var root) ? root : null;

  public IReadOnlyCollection<string> ComponentIds => components.Keys.ToArray();

  public bool TryGetComponent(string componentId, out ComponentNode component) => components.TryGetValue(componentId, out component!);

  /// <summary>The catalog of one component: its @catalogId, else the surface default.</summary>
  public string CatalogOf(ComponentNode component) => component.CatalogId ?? CatalogId;

  /// <summary>A user edit: the data model takes the value, and the path stays pending until its commit. The editor key names the rendered instance.</summary>
  public void WriteUserValue(string path, JsonNode? value, string? editorKey = null, bool isViewState = false)
  {
    var pointer = JsonPointer.Normalize(path);
    lock (editSync)
    {
      var before = DataModel.Get(pointer);
      DataModel.Set(pointer, value);
      pendingEdits.TryAdd(pointer, before);
    }

    UserValueWritten?.Invoke(this, new UserValueWrittenEventArgs(SurfaceId, pointer, editorKey, isViewState));
  }

  /// <summary>The save state of one rendered instance. None until the instance edits.</summary>
  public SurfaceSaveState SaveStateOf(string editorKey)
  {
    lock (editSync)
    {
      return saveStates.TryGetValue(editorKey, out var state) ? state : SurfaceSaveState.None;
    }
  }

  /// <summary>Sets the save state of the instances that made edits. The app's save sets it; no A2UI message does.</summary>
  public void SetSaveState(IEnumerable<string> editorKeys, SurfaceSaveState state)
  {
    ArgumentNullException.ThrowIfNull(editorKeys);
    string[] changed;
    lock (editSync)
    {
      changed = editorKeys.Distinct(StringComparer.Ordinal).Where(key => (saveStates.TryGetValue(key, out var current) ? current : SurfaceSaveState.None) != state).ToArray();
      foreach (var key in changed)
      {
        saveStates[key] = state;
      }
    }

    if (changed.Length > 0)
    {
      SaveStateChanged?.Invoke(this, new SaveStateChangedEventArgs(changed, state));
    }
  }

  /// <summary>Ends the pending edit at the path. Raises ValueCommitted when the value differs from the value before the edit. True when it raised.</summary>
  public bool Commit(string path, string componentId)
  {
    var pointer = JsonPointer.Normalize(path);
    JsonNode? value;
    lock (editSync)
    {
      if (!pendingEdits.Remove(pointer, out var before))
      {
        return false;
      }

      value = DataModel.Get(pointer);
      if (JsonNode.DeepEquals(before, value))
      {
        return false;
      }
    }

    ValueCommitted?.Invoke(this, new ValueCommittedEventArgs(SurfaceId, pointer, componentId, value));
    return true;
  }

  /// <summary>The surface as one createSurface envelope. Applying it to a processor without this surface shows the same surface again.</summary>
  public AgentToRendererEnvelope ToSnapshot() => new()
  {
    Version = A2UIConstants.ProtocolVersion,
    CreateSurface = new CreateSurfaceMessage
    {
      SurfaceId = SurfaceId,
      CatalogId = CatalogId,
      SendDataModel = SendDataModel,

      // Sorted by id, so the same surface always gives the same text and the same content hash.
      Components = components.Values.OrderBy(component => component.Id, StringComparer.Ordinal).Select(component => (JsonObject)component.Properties.DeepClone()).ToList(),
      DataModel = DataModel.Snapshot(),
      Metadata = (JsonObject?)Metadata?.DeepClone(),
    },
  };

  /// <summary>Agent data replaces the user's pending edits on related paths, before subscribers see the new data.</summary>
  internal void ApplyAgentData(string path, JsonNode? value)
  {
    var tokens = JsonPointer.Parse(path);

    // A null at an array index removes the item and shifts the rest, so the whole array is related.
    var scope = value is null && tokens.Length > 0 && tokens[^1].All(char.IsAsciiDigit) ? JsonPointer.Format(tokens[..^1]) : JsonPointer.Format(tokens);
    lock (editSync)
    {
      foreach (var pendingPath in pendingEdits.Keys.Where(pendingPath => DataModel.IsRelated(pendingPath, scope)).ToArray())
      {
        pendingEdits.Remove(pendingPath);
      }

      DataModel.Set(path, value);
    }
  }

  internal void ApplyComponents(IReadOnlyList<ComponentNode> updated)
  {
    foreach (var component in updated)
    {
      components[component.Id] = component;
    }

    ComponentsChanged?.Invoke(this, new ComponentsChangedEventArgs(updated.Select(component => component.Id).ToArray()));
  }
}

/// <summary>All live surfaces by id. Surfaces do not wait for each other.</summary>
public sealed class SurfaceStore
{
  private readonly ConcurrentDictionary<string, Surface> surfaces = new(StringComparer.Ordinal);

  public event EventHandler<Surface>? SurfaceCreated;

  public event EventHandler<Surface>? SurfaceDeleted;

  public bool TryGet(string surfaceId, out Surface surface) => surfaces.TryGetValue(surfaceId, out surface!);

  internal bool TryAdd(Surface surface)
  {
    if (!surfaces.TryAdd(surface.SurfaceId, surface))
    {
      return false;
    }

    SurfaceCreated?.Invoke(this, surface);
    return true;
  }

  internal bool TryRemove(string surfaceId)
  {
    if (!surfaces.TryRemove(surfaceId, out var surface))
    {
      return false;
    }

    SurfaceDeleted?.Invoke(this, surface);
    return true;
  }
}
