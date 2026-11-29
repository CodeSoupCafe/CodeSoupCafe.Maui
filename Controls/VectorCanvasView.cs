namespace CodeSoupCafe.Maui.Controls;

using System.ComponentModel;
using CodeSoupCafe.Maui.Graphics.Vector;
using Microsoft.Extensions.Logging;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

/// <summary>A tapped element: its id and the tap point in picture space.</summary>
public sealed class VectorElementTappedEventArgs(string elementId, SKPoint picturePoint) : EventArgs
{
  public string ElementId { get; } = elementId;

  public SKPoint PicturePoint { get; } = picturePoint;
}

/// <summary>Shows any vector document with pinch, pan, tap zoom, double tap, wheel, and tap select. The picture replays with one matrix on each paint, then the overlays and the minimap draw over it.</summary>
public class VectorCanvasView : SKCanvasView
{
  public static readonly BindableProperty SourceProperty = BindableProperty.Create(
    nameof(Source),
    typeof(string),
    typeof(VectorCanvasView),
    propertyChanged: (bindable, _, _) => ((VectorCanvasView)bindable).LoadSource());

  public static readonly BindableProperty SourceResolverProperty = BindableProperty.Create(
    nameof(SourceResolver),
    typeof(IVectorSourceResolver),
    typeof(VectorCanvasView),
    defaultValueCreator: _ => VectorSourceResolver.CreateDefault(),
    propertyChanged: (bindable, _, _) => ((VectorCanvasView)bindable).LoadSource());

  public static readonly BindableProperty DocumentProperty = BindableProperty.Create(
    nameof(Document),
    typeof(VectorDocument),
    typeof(VectorCanvasView),
    propertyChanged: (bindable, _, _) => ((VectorCanvasView)bindable).OnDocumentChanged());

  public static readonly BindableProperty ViewportProperty = BindableProperty.Create(
    nameof(Viewport),
    typeof(VectorViewport),
    typeof(VectorCanvasView),
    defaultValueCreator: _ => new VectorViewport(),
    propertyChanged: (bindable, oldValue, newValue) => ((VectorCanvasView)bindable).OnViewportChanged((VectorViewport?)oldValue, (VectorViewport?)newValue));

  public static readonly BindableProperty SelectedElementIdProperty = BindableProperty.Create(
    nameof(SelectedElementId),
    typeof(string),
    typeof(VectorCanvasView),
    defaultBindingMode: BindingMode.TwoWay,
    propertyChanged: (bindable, _, _) => ((VectorCanvasView)bindable).InvalidateSurface());

  public static readonly BindableProperty GesturesProperty = BindableProperty.Create(
    nameof(Gestures),
    typeof(IReadOnlyList<IVectorGesture>),
    typeof(VectorCanvasView),
    propertyChanged: (bindable, _, _) => ((VectorCanvasView)bindable).RebuildGestureChain());

  public static readonly BindableProperty OverlaysProperty = BindableProperty.Create(
    nameof(Overlays),
    typeof(IReadOnlyList<IVectorOverlay>),
    typeof(VectorCanvasView),
    propertyChanged: (bindable, _, _) => ((VectorCanvasView)bindable).OnOverlaysChanged());

  public static readonly BindableProperty ShowMinimapProperty = BindableProperty.Create(
    nameof(ShowMinimap),
    typeof(bool),
    typeof(VectorCanvasView),
    propertyChanged: (bindable, _, _) => ((VectorCanvasView)bindable).OnMinimapChanged());

  public static readonly BindableProperty MinimapCornerProperty = BindableProperty.Create(
    nameof(MinimapCorner),
    typeof(VectorMinimapCorner),
    typeof(VectorCanvasView),
    VectorMinimapCorner.BottomRight,
    propertyChanged: (bindable, _, _) => ((VectorCanvasView)bindable).OnMinimapChanged());

  private readonly long startTimestamp = TimeProvider.System.GetTimestamp();
  private readonly CoalescedMainThreadAction viewportRedraw;
  private readonly CoalescedMainThreadAction overlayRedraw;
  private readonly VectorMinimapInteraction minimapInteraction = new();
  private readonly VectorThumbnailCache minimapThumbnails = new();
  private VectorGestureChain gestureChain = new(VectorGestureDefaults.CreateDefaultGestures());
  private IReadOnlyList<IVectorOverlay> activeOverlays = VectorOverlayDefaults.CreateDefaultOverlays();
  private VectorViewport? subscribedViewport;
  private IReadOnlyList<INotifyPropertyChanged> subscribedOverlays = [];
  private CancellationTokenSource? loadCancellation;
  private int loadVersion;
  private int stateVersionAtLastDocument;

  // The view is built on the main thread, so its dispatcher is known here; viewport changes may come from any thread.
  public VectorCanvasView()
  {
    var mainDispatcher = Microsoft.Maui.Dispatching.Dispatcher.GetForCurrentThread();
    viewportRedraw = new CoalescedMainThreadAction(mainDispatcher, RedrawForViewport);
    overlayRedraw = new CoalescedMainThreadAction(mainDispatcher, InvalidateSurface);
    EnableTouchEvents = true;
    SubscribeViewport(Viewport);
    SubscribeOverlays();
  }

  /// <summary>Raised when a tap selects an element. A tap on no element clears SelectedElementId and raises nothing.</summary>
  public event EventHandler<VectorElementTappedEventArgs>? ElementTapped;

  /// <summary>Raised on the main thread once per main-thread turn in which the viewport changed.</summary>
  public event EventHandler? ViewportChanged;

  /// <summary>Raised on the main thread when a user gesture ends: the last pointer lifts, the minimap is released, a wheel step, or a cancel.</summary>
  public event EventHandler? InteractionEnded;

  /// <summary>A source string for SourceResolver: inline SVG, a CscIcons constant, or an app package SVG by default.</summary>
  public string? Source
  {
    get => (string?)GetValue(SourceProperty);
    set => SetValue(SourceProperty, value);
  }

  /// <summary>Decides which source forms are allowed. The default allows no network.</summary>
  public IVectorSourceResolver SourceResolver
  {
    get => (IVectorSourceResolver)GetValue(SourceResolverProperty);
    set => SetValue(SourceResolverProperty, value);
  }

  /// <summary>The loaded content. Set it directly for a picture or drawable source, or let Source load it.</summary>
  public VectorDocument? Document
  {
    get => (VectorDocument?)GetValue(DocumentProperty);
    set => SetValue(DocumentProperty, value);
  }

  /// <summary>The viewport in picture space. Share one instance with a minimap or save its State.</summary>
  public VectorViewport Viewport
  {
    get => (VectorViewport)GetValue(ViewportProperty);
    set => SetValue(ViewportProperty, value);
  }

  /// <summary>The selected element. A new document clears it when it has no element with this id.</summary>
  public string? SelectedElementId
  {
    get => (string?)GetValue(SelectedElementIdProperty);
    set => SetValue(SelectedElementIdProperty, value);
  }

  /// <summary>The gesture chain in order. Null uses VectorGestureDefaults.CreateDefaultGestures. Gestures hold touch state, so do not share one list between views.</summary>
  public IReadOnlyList<IVectorGesture>? Gestures
  {
    get => (IReadOnlyList<IVectorGesture>?)GetValue(GesturesProperty);
    set => SetValue(GesturesProperty, value);
  }

  /// <summary>The overlays in drawing order. Null uses VectorOverlayDefaults.CreateDefaultOverlays (the selection outline). An empty list draws none.</summary>
  public IReadOnlyList<IVectorOverlay>? Overlays
  {
    get => (IReadOnlyList<IVectorOverlay>?)GetValue(OverlaysProperty);
    set => SetValue(OverlaysProperty, value);
  }

  /// <summary>Draws a minimap in MinimapCorner. Drag its visible area to pan; tap it to center there.</summary>
  public bool ShowMinimap
  {
    get => (bool)GetValue(ShowMinimapProperty);
    set => SetValue(ShowMinimapProperty, value);
  }

  public VectorMinimapCorner MinimapCorner
  {
    get => (VectorMinimapCorner)GetValue(MinimapCornerProperty);
    set => SetValue(MinimapCornerProperty, value);
  }

  /// <summary>Shows the whole picture and keeps the rotation.</summary>
  public void ZoomToFit()
  {
    if (Document is { } document)
    {
      ApplyCommand(VectorViewportMath.Fit(document.Bounds) with { Rotation = Viewport.Rotation });
    }
  }

  /// <summary>Shows the whole picture with no rotation.</summary>
  public void Reset()
  {
    if (Document is { } document)
    {
      ApplyCommand(VectorViewportMath.Fit(document.Bounds));
    }
  }

  /// <summary>Fits a picture-space rectangle. False when there is no document or the view has no size yet.</summary>
  public bool ZoomToRect(SKRect pictureRect)
  {
    if (Document is not { } document || CanvasSize.Width <= 0 || CanvasSize.Height <= 0 || pictureRect.Width <= 0 || pictureRect.Height <= 0)
    {
      return false;
    }

    ApplyCommand(VectorViewportMath.ZoomToRect(Viewport.State, pictureRect, CanvasSize, document.Bounds, Viewport.Limits));
    return true;
  }

  /// <summary>Fits the bounds of an element. False when the document cannot hit test or has no such element.</summary>
  public bool ZoomToElement(string elementId)
  {
    ArgumentNullException.ThrowIfNull(elementId);
    return Document?.HitTester is { } hitTester && hitTester.TryGetElementBounds(elementId, out var bounds) && ZoomToRect(bounds);
  }

  // A view off screen ends its gesture, so the viewport lease never stays open, and lets go of a long-lived viewport and its overlays.
  protected override void OnHandlerChanged()
  {
    base.OnHandlerChanged();
    if (Handler is null)
    {
      CancelTouches();
      minimapThumbnails.Clear();
      UnsubscribeViewport(subscribedViewport);
      UnsubscribeOverlays();
    }
    else
    {
      SubscribeViewport(Viewport);
      SubscribeOverlays();
      InvalidateSurface();
    }
  }

  protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
  {
    base.OnPaintSurface(e);
    var canvas = e.Surface.Canvas;
    canvas.Clear(SKColors.Transparent);
    if (Document is not { } document || e.Info.Width <= 0 || e.Info.Height <= 0)
    {
      return;
    }

    var viewSize = new SKSize(e.Info.Width, e.Info.Height);
    var viewport = Viewport;
    if (viewport.ViewSize != viewSize)
    {
      viewport.ViewSize = viewSize;
    }

    var state = viewport.State;
    var matrix = VectorViewportMath.ToMatrix(state, viewSize, document.Bounds);
    canvas.Save();
    canvas.SetMatrix(canvas.TotalMatrix.PreConcat(matrix));
    canvas.DrawPicture(document.Picture);
    canvas.Restore();

    var pixelDensity = PixelDensity();
    var drawContext = new VectorDrawContext(document, state, matrix, viewSize, pixelDensity, SelectedElementId);
    foreach (var overlay in activeOverlays)
    {
      DrawOverlay(canvas, overlay, drawContext);
    }

    if (MinimapTarget(document, viewSize) is { } minimap)
    {
      VectorMinimapRenderer.Draw(canvas, minimap.Box, document, state, viewSize, minimapThumbnails, pixelDensity);
    }
  }

  protected override void OnTouch(SKTouchEventArgs e)
  {
    base.OnTouch(e);
    var action = ToVectorAction(e.ActionType);
    if (action is null || Document is not { } document || CanvasSize.Width <= 0 || CanvasSize.Height <= 0)
    {
      return;
    }

    if (action == VectorTouchAction.Cancelled)
    {
      CancelTouches();
      e.Handled = true;
      InteractionEnded?.Invoke(this, EventArgs.Empty);
      return;
    }

    if (RouteToMinimap(e, action.Value, document))
    {
      e.Handled = true;
      if (action == VectorTouchAction.Released)
      {
        InteractionEnded?.Invoke(this, EventArgs.Empty);
      }

      return;
    }

    var touch = new VectorTouch(e.Id, action.Value, e.Location, TimeProvider.System.GetElapsedTime(startTimestamp), e.WheelDelta);
    gestureChain.Dispatch(touch, new VectorGestureTarget(Viewport, document, CanvasSize, PixelDensity(), SelectElement));

    // A handled press is what keeps the move and release events coming.
    e.Handled = true;
    if (action == VectorTouchAction.WheelChanged || (action == VectorTouchAction.Released && !gestureChain.IsActive))
    {
      InteractionEnded?.Invoke(this, EventArgs.Empty);
    }
  }

  private static VectorTouchAction? ToVectorAction(SKTouchAction action) => action switch
  {
    SKTouchAction.Pressed => VectorTouchAction.Pressed,
    SKTouchAction.Moved => VectorTouchAction.Moved,
    SKTouchAction.Released => VectorTouchAction.Released,
    SKTouchAction.Cancelled => VectorTouchAction.Cancelled,
    SKTouchAction.WheelChanged => VectorTouchAction.WheelChanged,
    _ => null,
  };

  // A press in the minimap while no canvas gesture runs belongs to the minimap until its release.
  private bool RouteToMinimap(SKTouchEventArgs e, VectorTouchAction action, VectorDocument document)
  {
    if (MinimapTarget(document, CanvasSize) is not { } target)
    {
      return false;
    }

    switch (action)
    {
      case VectorTouchAction.Pressed:
        return !gestureChain.IsActive && minimapInteraction.Press(e.Id, e.Location, target);
      case VectorTouchAction.Moved when minimapInteraction.OwnsPointer(e.Id):
        minimapInteraction.Move(e.Id, e.Location, target);
        return true;
      case VectorTouchAction.Released when minimapInteraction.OwnsPointer(e.Id):
        minimapInteraction.Release(e.Id, e.Location, target);
        return true;
      default:
        return false;
    }
  }

  private VectorMinimapTarget? MinimapTarget(VectorDocument document, SKSize viewSize)
  {
    if (!ShowMinimap || viewSize.Width <= 0 || viewSize.Height <= 0)
    {
      return null;
    }

    var pixelDensity = PixelDensity();
    var box = VectorMinimapLayout.CornerBox(viewSize, document.Bounds, MinimapCorner, pixelDensity);
    return box.IsEmpty ? null : new VectorMinimapTarget(Viewport, document.Bounds, box, viewSize, pixelDensity);
  }

  // One bad overlay must not stop the content, the other overlays, or the minimap.
  private static void DrawOverlay(SKCanvas canvas, IVectorOverlay overlay, VectorDrawContext context)
  {
    canvas.Save();
    try
    {
      overlay.Draw(canvas, context);
    }
    catch (Exception exception)
    {
      Logger?.LogError(exception, "[VectorCanvasView] The overlay {Overlay} failed to draw", overlay.GetType().Name);
    }
    finally
    {
      canvas.Restore();
    }
  }

  private float PixelDensity() => Width > 0 ? (float)(CanvasSize.Width / Width) : 1f;

  private void SelectElement(string? elementId, SKPoint picturePoint)
  {
    SelectedElementId = elementId;
    if (elementId is not null)
    {
      ElementTapped?.Invoke(this, new VectorElementTappedEventArgs(elementId, picturePoint));
    }
  }

  private void CancelTouches()
  {
    gestureChain.Cancel();
    minimapInteraction.Cancel();
  }

  // The view's own commands are not a restore, so the next document still fits.
  private void ApplyCommand(VectorViewportState state)
  {
    Viewport.Apply(state);
    stateVersionAtLastDocument = Viewport.AppliedStateVersion;
  }

  private void RebuildGestureChain()
  {
    gestureChain.Cancel();
    gestureChain = new VectorGestureChain(Gestures ?? VectorGestureDefaults.CreateDefaultGestures());
  }

  private void OnOverlaysChanged()
  {
    UnsubscribeOverlays();
    activeOverlays = Overlays ?? VectorOverlayDefaults.CreateDefaultOverlays();
    if (Handler is not null)
    {
      SubscribeOverlays();
    }

    InvalidateSurface();
  }

  private void OnMinimapChanged()
  {
    minimapInteraction.Cancel();
    InvalidateSurface();
  }

  // A new document fits, unless someone applied a state since the last document (a restore, or an agent that sent source and viewport together).
  private void OnDocumentChanged()
  {
    CancelTouches();
    var document = Document;
    if (document is not null)
    {
      var viewport = Viewport;
      viewport.Apply(viewport.AppliedStateVersion == stateVersionAtLastDocument
        ? VectorViewportMath.Fit(document.Bounds)
        : VectorViewportMath.ClampCenter(viewport.State, document.Bounds));
      stateVersionAtLastDocument = viewport.AppliedStateVersion;
    }

    // A selection that the new document also has stays, so an agent can send the source and the selection together.
    if (SelectedElementId is { } selected && document?.HitTester?.TryGetElementBounds(selected, out _) != true)
    {
      SelectedElementId = null;
    }

    InvalidateSurface();
  }

  private void OnViewportChanged(VectorViewport? oldViewport, VectorViewport? newViewport)
  {
    CancelTouches();
    UnsubscribeViewport(oldViewport);
    SubscribeViewport(newViewport);
    stateVersionAtLastDocument = 0;
    if (newViewport is not null && Document is not null)
    {
      OnDocumentChanged();
      return;
    }

    InvalidateSurface();
  }

  private void SubscribeViewport(VectorViewport? viewport)
  {
    if (viewport is null || ReferenceEquals(viewport, subscribedViewport))
    {
      return;
    }

    subscribedViewport = viewport;
    viewport.PropertyChanged += OnViewportPropertyChanged;
  }

  private void UnsubscribeViewport(VectorViewport? viewport)
  {
    if (viewport is null)
    {
      return;
    }

    viewport.PropertyChanged -= OnViewportPropertyChanged;
    if (ReferenceEquals(viewport, subscribedViewport))
    {
      subscribedViewport = null;
    }
  }

  // An overlay that reports changes redraws the canvas; any other overlay draws with the next paint.
  private void SubscribeOverlays()
  {
    UnsubscribeOverlays();
    var observable = activeOverlays.OfType<INotifyPropertyChanged>().Distinct().ToArray();
    foreach (var overlay in observable)
    {
      overlay.PropertyChanged += OnOverlayPropertyChanged;
    }

    subscribedOverlays = observable;
  }

  private void UnsubscribeOverlays()
  {
    foreach (var overlay in subscribedOverlays)
    {
      overlay.PropertyChanged -= OnOverlayPropertyChanged;
    }

    subscribedOverlays = [];
  }

  private void OnOverlayPropertyChanged(object? sender, PropertyChangedEventArgs e) => overlayRedraw.Request();

  // The canvas writes ViewSize itself while it paints, so that change is not a viewport change.
  private void OnViewportPropertyChanged(object? sender, PropertyChangedEventArgs e)
  {
    if (e.PropertyName != nameof(VectorViewport.ViewSize))
    {
      viewportRedraw.Request();
    }
  }

  private void RedrawForViewport()
  {
    InvalidateSurface();
    ViewportChanged?.Invoke(this, EventArgs.Empty);
  }

  // A newer Source wins: a load that finishes late is dropped. Every failure is caught and logged.
  private async void LoadSource()
  {
    var version = ++loadVersion;
    loadCancellation?.Cancel();
    loadCancellation?.Dispose();
    loadCancellation = null;
    var source = Source;
    if (string.IsNullOrWhiteSpace(source))
    {
      Document = null;
      return;
    }

    var cancellation = new CancellationTokenSource();
    loadCancellation = cancellation;
    var resolver = SourceResolver;
    try
    {
      var document = await Task.Run(() => resolver.Resolve(source).LoadAsync(cancellation.Token), cancellation.Token);
      if (version == loadVersion)
      {
        Document = document;
      }
    }
    catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
    {
      Logger?.LogDebug("[VectorCanvasView] A newer source replaced a load of {Length} characters", source.Length);
    }
    catch (Exception exception)
    {
      Logger?.LogError(exception, "[VectorCanvasView] Failed to load a source of {Length} characters", source.Length);
    }
  }

  private static ILogger<VectorCanvasView>? Logger => IPlatformApplication.Current?.Services?.GetService<ILogger<VectorCanvasView>>();
}
