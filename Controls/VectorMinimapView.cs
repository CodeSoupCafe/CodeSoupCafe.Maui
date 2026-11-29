namespace CodeSoupCafe.Maui.Controls;

using System.ComponentModel;
using CodeSoupCafe.Maui.Graphics.Vector;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

/// <summary>The whole picture fitted, with the visible area of the canvas that shares its Viewport. Drag the area to pan; tap to center there.</summary>
public class VectorMinimapView : SKCanvasView
{
  public static readonly BindableProperty DocumentProperty = BindableProperty.Create(
    nameof(Document),
    typeof(VectorDocument),
    typeof(VectorMinimapView),
    propertyChanged: (bindable, _, _) => ((VectorMinimapView)bindable).OnContentChanged());

  public static readonly BindableProperty ViewportProperty = BindableProperty.Create(
    nameof(Viewport),
    typeof(VectorViewport),
    typeof(VectorMinimapView),
    propertyChanged: (bindable, _, newValue) => ((VectorMinimapView)bindable).OnViewportChanged((VectorViewport?)newValue));

  private readonly VectorMinimapInteraction interaction = new();
  private readonly VectorThumbnailCache thumbnails = new();
  private readonly CoalescedMainThreadAction redraw;
  private VectorViewport? subscribedViewport;

  // The view is built on the main thread; viewport changes may come from any thread.
  public VectorMinimapView()
  {
    redraw = new CoalescedMainThreadAction(Microsoft.Maui.Dispatching.Dispatcher.GetForCurrentThread(), InvalidateSurface);
    EnableTouchEvents = true;
  }

  /// <summary>The canvas document. Bind it to VectorCanvasView.Document.</summary>
  public VectorDocument? Document
  {
    get => (VectorDocument?)GetValue(DocumentProperty);
    set => SetValue(DocumentProperty, value);
  }

  /// <summary>The canvas viewport. Bind it to VectorCanvasView.Viewport.</summary>
  public VectorViewport? Viewport
  {
    get => (VectorViewport?)GetValue(ViewportProperty);
    set => SetValue(ViewportProperty, value);
  }

  protected override void OnHandlerChanged()
  {
    base.OnHandlerChanged();
    if (Handler is null)
    {
      interaction.Cancel();
      thumbnails.Clear();
      Subscribe(null);
    }
    else
    {
      Subscribe(Viewport);
      InvalidateSurface();
    }
  }

  protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
  {
    base.OnPaintSurface(e);
    var canvas = e.Surface.Canvas;
    canvas.Clear(SKColors.Transparent);
    if (Target(new SKSize(e.Info.Width, e.Info.Height)) is { } target && Document is { } document)
    {
      VectorMinimapRenderer.Draw(canvas, target.Box, document, target.Viewport.State, target.CanvasViewSize, thumbnails, target.PixelDensity);
    }
  }

  protected override void OnTouch(SKTouchEventArgs e)
  {
    base.OnTouch(e);
    if (e.ActionType == SKTouchAction.Cancelled)
    {
      interaction.Cancel();
      return;
    }

    if (Target(CanvasSize) is not { } target)
    {
      return;
    }

    switch (e.ActionType)
    {
      case SKTouchAction.Pressed:
        e.Handled = interaction.Press(e.Id, e.Location, target);
        break;
      case SKTouchAction.Moved:
        interaction.Move(e.Id, e.Location, target);
        e.Handled = interaction.OwnsPointer(e.Id);
        break;
      case SKTouchAction.Released:
        e.Handled = interaction.OwnsPointer(e.Id);
        interaction.Release(e.Id, e.Location, target);
        break;
    }
  }

  private VectorMinimapTarget? Target(SKSize size)
  {
    if (Document is not { } document || Viewport is not { } viewport || size.Width <= 0 || size.Height <= 0)
    {
      return null;
    }

    var box = VectorMinimapLayout.FitBox(document.Bounds, SKRect.Create(size));
    var pixelDensity = Width > 0 ? (float)(size.Width / Width) : 1f;
    return box.IsEmpty ? null : new VectorMinimapTarget(viewport, document.Bounds, box, viewport.ViewSize, pixelDensity);
  }

  private void OnContentChanged()
  {
    interaction.Cancel();
    InvalidateSurface();
  }

  private void OnViewportChanged(VectorViewport? viewport)
  {
    interaction.Cancel();
    if (Handler is not null)
    {
      Subscribe(viewport);
    }

    InvalidateSurface();
  }

  private void Subscribe(VectorViewport? viewport)
  {
    if (ReferenceEquals(viewport, subscribedViewport))
    {
      return;
    }

    if (subscribedViewport is not null)
    {
      subscribedViewport.PropertyChanged -= OnViewportPropertyChanged;
    }

    subscribedViewport = viewport;
    if (viewport is not null)
    {
      viewport.PropertyChanged += OnViewportPropertyChanged;
    }
  }

  private void OnViewportPropertyChanged(object? sender, PropertyChangedEventArgs e) => redraw.Request();
}
