namespace CodeSoupCafe.Maui.AgentUI.Catalog.Library;

using System.Text.Json.Nodes;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Graphics.Vector;
using Microsoft.Extensions.Logging;

/// <summary>VectorCanvas on VectorCanvasView. Viewport and selectedElementId are two-way; a tap on an element runs the action with elementId, pictureX, and pictureY.</summary>
public sealed class VectorCanvasAdapter(IVectorSourceResolver sourceResolver, VectorCanvasViewRegistry canvases) : ComponentAdapter<VectorCanvasAdapter.CanvasView>
{
  private static readonly Lazy<JsonObject> CanvasSchema = new(BuildSchema);

  public override string ComponentName => LibraryComponent.VectorCanvas;

  public override JsonObject Schema => (JsonObject)CanvasSchema.Value.DeepClone();

  protected override CanvasView CreateView(ComponentContext context)
  {
    var view = new CanvasView(context.Surface.SurfaceId, context.Node.Id)
    {
      SourceResolver = sourceResolver,
      HeightRequest = LibraryTheme.VectorCanvasHeight,
    };
    canvases.Add(view);
    view.ViewportChanged += (_, _) => WriteViewport(view, context);

    // ViewportChanged comes a turn later, so the end of a gesture writes the viewport itself before the commit.
    view.InteractionEnded += (_, _) =>
    {
      WriteViewport(view, context);
      context.Commit(LibraryProperty.Viewport);
    };
    view.PropertyChanged += (_, e) =>
    {
      if (e.PropertyName == nameof(VectorCanvasView.SelectedElementId) && context.Node[LibraryProperty.SelectedElementId] is not null)
      {
        context.Write(LibraryProperty.SelectedElementId, view.SelectedElementId is { } id ? JsonValue.Create(id) : null);
        context.Commit(LibraryProperty.SelectedElementId);
      }
    };
    view.ElementTapped += (_, e) => context.RunAction(BasicProperty.Action, new Dictionary<string, JsonNode?>(StringComparer.Ordinal)
    {
      [LibraryProperty.ElementId] = JsonValue.Create(e.ElementId),
      [LibraryProperty.PictureX] = JsonValue.Create((double)e.PicturePoint.X),
      [LibraryProperty.PictureY] = JsonValue.Create((double)e.PicturePoint.Y),
    });
    return view;
  }

  protected override void UpdateView(CanvasView view, ComponentContext context)
  {
    var source = context.String(LibraryProperty.Source);
    if (view.Source != source)
    {
      view.Source = source;
    }

    ApplyGestures(view, context);
    view.ShowMinimap = context.Boolean(LibraryProperty.Minimap);
    ApplyLimits(view, context);
    if (context.Node[LibraryProperty.Viewport] is { } viewportBinding && context.Resolve(viewportBinding) is JsonObject viewport)
    {
      ApplyViewport(view, viewport);
    }

    if (context.Node[LibraryProperty.SelectedElementId] is not null)
    {
      var selected = context.String(LibraryProperty.SelectedElementId);
      if (view.SelectedElementId != selected)
      {
        view.SelectedElementId = selected;
      }
    }
  }

  // The gesture chain is rebuilt only when the names or the read-only state change, so a data patch never drops a touch in progress.
  private static void ApplyGestures(CanvasView view, ComponentContext context)
  {
    IReadOnlyList<string>? names = context.Node[LibraryProperty.Gestures] is null ? null : context.StringList(LibraryProperty.Gestures);
    var isReadOnly = context.Surface.IsReadOnly;
    var isSameNames = names is null ? view.GestureNames is null : view.GestureNames is not null && names.SequenceEqual(view.GestureNames, StringComparer.Ordinal);
    if (isSameNames && view.HasReadOnlyGestures == isReadOnly)
    {
      return;
    }

    view.GestureNames = names;
    view.HasReadOnlyGestures = isReadOnly;
    var gestures = names is null ? null : VectorGestureNames.Create(names, context.Logger);

    // A read-only canvas still pans and zooms, but a tap selects nothing and runs no action.
    view.Gestures = isReadOnly ? (gestures ?? VectorGestureDefaults.CreateDefaultGestures()).Where(gesture => gesture is not TapSelectGesture).ToArray() : gestures;
  }

  private static void ApplyLimits(CanvasView view, ComponentContext context)
  {
    var minimum = context.Number(LibraryProperty.MinScale) ?? VectorScaleLimits.DefaultMinimum;
    var maximum = context.Number(LibraryProperty.MaxScale) ?? VectorScaleLimits.DefaultMaximum;
    if (!double.IsFinite(minimum) || !double.IsFinite(maximum) || minimum <= 0 || maximum < minimum)
    {
      context.Logger.LogWarning("[A2UI] VectorCanvas {ComponentId} has a bad scale range {Minimum} to {Maximum}", context.Node.Id, minimum, maximum);
      return;
    }

    view.Viewport.MinimumScale = minimum;
    view.Viewport.MaximumScale = maximum;
  }

  // A value this view wrote, or already applied, is not applied again, so the model never echoes a gesture back.
  private static void ApplyViewport(CanvasView view, JsonObject viewport)
  {
    var current = view.Viewport.State;
    var state = new VectorViewportState(
      view.Viewport.Limits.Clamp(Read(viewport, LibraryProperty.Scale) ?? current.Scale),
      Read(viewport, LibraryProperty.CenterX) ?? current.CenterX,
      Read(viewport, LibraryProperty.CenterY) ?? current.CenterY,
      Read(viewport, LibraryProperty.Rotation) ?? current.Rotation);
    if (view.LastSyncedViewport == state)
    {
      return;
    }

    view.LastSyncedViewport = state;
    view.Viewport.Apply(state);
  }

  // Pan and zoom on a read-only canvas is view state; it is not written to the data model.
  private static void WriteViewport(CanvasView view, ComponentContext context)
  {
    var state = view.Viewport.State;
    if (context.Surface.IsReadOnly || context.Node[LibraryProperty.Viewport] is null || view.LastSyncedViewport == state)
    {
      return;
    }

    view.LastSyncedViewport = state;
    context.WriteViewState(LibraryProperty.Viewport, new JsonObject
    {
      [LibraryProperty.Scale] = state.Scale,
      [LibraryProperty.CenterX] = state.CenterX,
      [LibraryProperty.CenterY] = state.CenterY,
      [LibraryProperty.Rotation] = state.Rotation,
    });
  }

  private static double? Read(JsonObject viewport, string name) =>
    viewport[name] is JsonValue value && value.TryGetValue<double>(out var number) && double.IsFinite(number) ? number : null;

  private static JsonObject BuildSchema() => new()
  {
    ["type"] = "object",
    ["description"] = "A zoomable, pannable vector picture such as a diagram, map, or floor plan. Tap an element with an id to select it.",
    ["properties"] = new JsonObject
    {
      ["component"] = new JsonObject { ["const"] = LibraryComponent.VectorCanvas },
      [LibraryProperty.Source] = Reference("DynamicString", "Inline SVG markup, or the name of an SVG file in the app."),
      [LibraryProperty.Viewport] = Reference("DataBinding", "Two-way. An object {scale, centerX, centerY, rotation} in picture units. Scale 1 shows the whole picture; rotation is in degrees."),
      [LibraryProperty.SelectedElementId] = Reference("DynamicString", "Two-way. The id of the selected SVG element. A tap on no element clears it."),
      [LibraryProperty.Gestures] = Reference("DynamicStringList", $"The gestures in order, from: {string.Join(", ", VectorGestureNames.All)}. Omit it for the default list (rotation off)."),
      [LibraryProperty.Minimap] = Reference("DynamicBoolean", "Shows a minimap in a corner. Drag its visible area to pan, tap it to center there."),
      [LibraryProperty.MinScale] = Reference("DynamicNumber", "The smallest scale. Default 1 (the whole picture)."),
      [LibraryProperty.MaxScale] = Reference("DynamicNumber", "The largest scale. Default 32."),
      [BasicProperty.Action] = Reference("Action", "Runs when the user taps an element with an id. An event context also gets elementId, pictureX, and pictureY."),
      ["weight"] = new JsonObject { ["$ref"] = "#/$defs/Weight" },
    },
    ["required"] = new JsonArray("component", LibraryProperty.Source),
  };

  private static JsonObject Reference(string commonType, string description) => new()
  {
    ["$ref"] = $"common_types.json#/$defs/{commonType}",
    ["description"] = description,
  };

  /// <summary>The canvas of one VectorCanvas component. It keeps the binding state that the adapter compares against.</summary>
  public sealed class CanvasView(string surfaceId, string componentId) : VectorCanvasView
  {
    public string SurfaceId { get; } = surfaceId;

    public string ComponentId { get; } = componentId;

    /// <summary>The dispatcher of the thread that built the view, or null where there is none (unit tests).</summary>
    internal IDispatcher? MainDispatcher { get; } = Microsoft.Maui.Dispatching.Dispatcher.GetForCurrentThread();

    internal VectorViewportState? LastSyncedViewport { get; set; }

    internal IReadOnlyList<string>? GestureNames { get; set; }

    /// <summary>True when the gesture chain was built for a read-only surface, without tap select.</summary>
    internal bool HasReadOnlyGestures { get; set; }
  }
}

/// <summary>A2UI gesture names to new gesture instances. Each canvas gets its own instances, because gestures hold touch state.</summary>
public static class VectorGestureNames
{
  public const string Pinch = "pinch";
  public const string Rotate = "rotate";
  public const string TapZoom = "tapZoom";
  public const string Pan = "pan";
  public const string DoubleTapZoom = "doubleTapZoom";
  public const string WheelZoom = "wheelZoom";
  public const string TapSelect = "tapSelect";

  private static readonly IReadOnlyDictionary<string, Func<IVectorGesture>> Factories = new Dictionary<string, Func<IVectorGesture>>(StringComparer.Ordinal)
  {
    [Pinch] = () => new PinchZoomGesture(),
    [Rotate] = () => new RotateGesture(),
    [TapZoom] = () => new TapZoomGesture(),
    [Pan] = () => new PanGesture(),
    [DoubleTapZoom] = () => new DoubleTapZoomGesture(),
    [WheelZoom] = () => new WheelZoomGesture(),
    [TapSelect] = () => new TapSelectGesture(),
  };

  public static IReadOnlyList<string> All { get; } = [Pinch, Rotate, TapZoom, Pan, DoubleTapZoom, WheelZoom, TapSelect];

  /// <summary>The gestures in the given order. An unknown name is logged and left out.</summary>
  public static IReadOnlyList<IVectorGesture> Create(IEnumerable<string> names, ILogger logger)
  {
    ArgumentNullException.ThrowIfNull(names);
    ArgumentNullException.ThrowIfNull(logger);
    var gestures = new List<IVectorGesture>();
    foreach (var name in names)
    {
      if (Factories.TryGetValue(name, out var create))
      {
        gestures.Add(create());
      }
      else
      {
        logger.LogWarning("[A2UI] VectorCanvas has no gesture named {GestureName}", name);
      }
    }

    return gestures;
  }
}

/// <summary>The VectorCanvas views that exist, so an agent's zoom call finds them by surface and component id. A view that is gone is dropped.</summary>
public sealed class VectorCanvasViewRegistry
{
  private readonly object sync = new();
  private readonly List<WeakReference<VectorCanvasAdapter.CanvasView>> views = [];

  public void Add(VectorCanvasAdapter.CanvasView view)
  {
    ArgumentNullException.ThrowIfNull(view);
    lock (sync)
    {
      views.RemoveAll(reference => !reference.TryGetTarget(out _));
      views.Add(new WeakReference<VectorCanvasAdapter.CanvasView>(view));
    }
  }

  /// <summary>Every live view of the component. Many surface views can show one surface, so there may be more than one.</summary>
  public IReadOnlyList<VectorCanvasAdapter.CanvasView> Find(string surfaceId, string componentId)
  {
    lock (sync)
    {
      var found = new List<VectorCanvasAdapter.CanvasView>();
      views.RemoveAll(reference => !reference.TryGetTarget(out _));
      foreach (var reference in views)
      {
        if (reference.TryGetTarget(out var view) && view.SurfaceId == surfaceId && view.ComponentId == componentId)
        {
          found.Add(view);
        }
      }

      return found;
    }
  }
}
