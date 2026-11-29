namespace CodeSoupCafe.Maui.Graphics.Vector;

using SkiaSharp;

public enum VectorMinimapCorner
{
  TopLeft = 0,
  TopRight = 1,
  BottomLeft = 2,
  BottomRight = 3,
}

/// <summary>Minimap sizes in device-independent units, and its colors.</summary>
public static class VectorMinimapDefaults
{
  public const float MaximumSize = 140;
  public const float Margin = 12;
  public const float ViewFraction = 0.3f;
  public const float FrameWidth = 1;
  public const float VisibleAreaStrokeWidth = 1.5f;

  public static SKColor BackgroundColor { get; } = new(0xFF, 0xFF, 0xFF, 0xE6);

  public static SKColor FrameColor { get; } = new(0x60, 0x7D, 0x8B, 0xC0);

  public static SKColor VisibleAreaFillColor { get; } = VectorOverlayDefaults.AccentColor.WithAlpha(0x33);

  public static SKColor VisibleAreaStrokeColor { get; } = VectorOverlayDefaults.AccentColor;
}

/// <summary>Pure minimap geometry. The box is where the whole picture is drawn fitted, in the coordinates of the view that draws it.</summary>
public static class VectorMinimapLayout
{
  /// <summary>The largest box with the picture's aspect inside the available area, centered.</summary>
  public static SKRect FitBox(SKRect pictureBounds, SKRect available)
  {
    if (pictureBounds.Width <= 0 || pictureBounds.Height <= 0 || available.Width <= 0 || available.Height <= 0)
    {
      return SKRect.Empty;
    }

    var ratio = FitMatrix.MaxScaleRatio(available.Width, available.Height, pictureBounds);
    var width = pictureBounds.Width * ratio;
    var height = pictureBounds.Height * ratio;
    return SKRect.Create(available.MidX - (width / 2f), available.MidY - (height / 2f), width, height);
  }

  /// <summary>The box of a minimap drawn in a corner of a canvas. Its longer side is a fraction of the shorter view side, at most MaximumSize.</summary>
  public static SKRect CornerBox(SKSize viewSize, SKRect pictureBounds, VectorMinimapCorner corner, float pixelDensity)
  {
    var side = Math.Min(VectorMinimapDefaults.MaximumSize * pixelDensity, Math.Min(viewSize.Width, viewSize.Height) * VectorMinimapDefaults.ViewFraction);
    var box = FitBox(pictureBounds, SKRect.Create(side, side));
    if (box.IsEmpty)
    {
      return SKRect.Empty;
    }

    var margin = VectorMinimapDefaults.Margin * pixelDensity;
    var isRight = corner is VectorMinimapCorner.TopRight or VectorMinimapCorner.BottomRight;
    var isBottom = corner is VectorMinimapCorner.BottomLeft or VectorMinimapCorner.BottomRight;
    var left = isRight ? viewSize.Width - margin - box.Width : margin;
    var top = isBottom ? viewSize.Height - margin - box.Height : margin;
    return SKRect.Create(left, top, box.Width, box.Height);
  }

  /// <summary>The picture-to-minimap matrix for a box.</summary>
  public static SKMatrix PictureToMinimap(SKRect pictureBounds, SKRect box)
  {
    var ratio = box.Width / pictureBounds.Width;
    return SKMatrix.CreateTranslation(box.Left, box.Top)
      .PreConcat(SKMatrix.CreateScale(ratio, ratio))
      .PreConcat(SKMatrix.CreateTranslation(-pictureBounds.Left, -pictureBounds.Top));
  }

  /// <summary>The visible area of the canvas in the minimap, as four corners. Rotation makes it a rotated rectangle.</summary>
  public static SKPoint[] VisibleQuad(VectorViewportState state, SKSize canvasViewSize, SKRect pictureBounds, SKRect box) =>
    PictureToMinimap(pictureBounds, box).MapPoints(VectorViewportMath.VisibleCorners(state, canvasViewSize, pictureBounds));
}

/// <summary>What a minimap touch needs. CanvasViewSize is the pixel size of the canvas; empty means it is not known yet.</summary>
public sealed record VectorMinimapTarget(VectorViewport Viewport, SKRect PictureBounds, SKRect Box, SKSize CanvasViewSize, float PixelDensity)
{
  public SKPoint ToPicture(SKPoint minimapPoint) =>
    VectorMinimapLayout.PictureToMinimap(PictureBounds, Box).TryInvert(out var inverse) ? inverse.MapPoint(minimapPoint) : new SKPoint(PictureBounds.MidX, PictureBounds.MidY);

  public bool IsInsideVisibleArea(SKPoint minimapPoint)
  {
    if (CanvasViewSize.Width <= 0 || CanvasViewSize.Height <= 0)
    {
      return false;
    }

    using var path = new SKPath();
    path.AddPoly(VectorMinimapLayout.VisibleQuad(Viewport.State, CanvasViewSize, PictureBounds, Box), close: true);
    return path.Contains(minimapPoint.X, minimapPoint.Y);
  }
}

/// <summary>Minimap touch: drag the visible area to pan, tap anywhere to center there. It holds a viewport lease from press to release, as a canvas gesture does.</summary>
public sealed class VectorMinimapInteraction
{
  private long? pointerId;
  private SKPoint pressLocation;
  private SKPoint lastLocation;
  private bool isDragging;
  private bool hasMoved;
  private IDisposable? viewportLease;

  public bool IsActive => pointerId is not null;

  public bool OwnsPointer(long id) => pointerId == id;

  /// <summary>True when the press is inside the box and the minimap takes the pointer.</summary>
  public bool Press(long id, SKPoint location, VectorMinimapTarget target)
  {
    ArgumentNullException.ThrowIfNull(target);
    if (pointerId is not null || !target.Box.Contains(location))
    {
      return false;
    }

    pointerId = id;
    pressLocation = location;
    lastLocation = location;
    hasMoved = false;
    isDragging = target.IsInsideVisibleArea(location);
    viewportLease = target.Viewport.BeginGesture();
    return true;
  }

  public void Move(long id, SKPoint location, VectorMinimapTarget target)
  {
    ArgumentNullException.ThrowIfNull(target);
    if (pointerId != id)
    {
      return;
    }

    hasMoved |= SKPoint.Distance(pressLocation, location) > VectorGestureDefaults.TouchSlop * target.PixelDensity;
    if (!isDragging || !hasMoved)
    {
      return;
    }

    var delta = target.ToPicture(location) - target.ToPicture(lastLocation);
    lastLocation = location;
    var state = target.Viewport.State;
    target.Viewport.ApplyFromGesture(VectorViewportMath.ClampCenter(state with { CenterX = state.CenterX + delta.X, CenterY = state.CenterY + delta.Y }, target.PictureBounds));
  }

  public void Release(long id, SKPoint location, VectorMinimapTarget target)
  {
    ArgumentNullException.ThrowIfNull(target);
    if (pointerId != id)
    {
      return;
    }

    try
    {
      if (!hasMoved)
      {
        var center = target.ToPicture(location);
        target.Viewport.ApplyFromGesture(VectorViewportMath.ClampCenter(target.Viewport.State with { CenterX = center.X, CenterY = center.Y }, target.PictureBounds));
      }
    }
    finally
    {
      Cancel();
    }
  }

  /// <summary>Drops the pointer and ends the lease, so a waiting outside write applies.</summary>
  public void Cancel()
  {
    pointerId = null;
    isDragging = false;
    hasMoved = false;
    viewportLease?.Dispose();
    viewportLease = null;
  }
}

/// <summary>One fitted thumbnail per minimap, as an image. The key is the document content hash plus the pixel size.</summary>
public sealed class VectorThumbnailCache
{
  private (string ContentHash, SKSizeI PixelSize)? key;
  private SKImage? image;

  public SKImage GetOrRender(VectorDocument document, SKSizeI pixelSize)
  {
    ArgumentNullException.ThrowIfNull(document);
    if (pixelSize.Width <= 0 || pixelSize.Height <= 0)
    {
      throw new ArgumentOutOfRangeException(nameof(pixelSize), pixelSize, "A thumbnail needs a size.");
    }

    var nextKey = (document.ContentHash, pixelSize);
    if (image is not null && key == nextKey)
    {
      return image;
    }

    using var surface = SKSurface.Create(new SKImageInfo(pixelSize.Width, pixelSize.Height, SKImageInfo.PlatformColorType, SKAlphaType.Premul))
      ?? throw new InvalidOperationException("Skia could not create a thumbnail surface.");
    surface.Canvas.Clear(SKColors.Transparent);
    surface.Canvas.SetMatrix(VectorMinimapLayout.PictureToMinimap(document.Bounds, SKRect.Create(pixelSize.Width, pixelSize.Height)));
    surface.Canvas.DrawPicture(document.Picture);
    var rendered = surface.Snapshot();
    image?.Dispose();
    image = rendered;
    key = nextKey;
    return rendered;
  }

  /// <summary>Frees the image. The next paint renders it again.</summary>
  public void Clear()
  {
    image?.Dispose();
    image = null;
    key = null;
  }
}

/// <summary>Draws a minimap into a box: frame, fitted thumbnail, and the visible area of the canvas. The canvas view and the minimap view share it.</summary>
public static class VectorMinimapRenderer
{
  public static void Draw(SKCanvas canvas, SKRect box, VectorDocument document, VectorViewportState state, SKSize canvasViewSize, VectorThumbnailCache thumbnails, float pixelDensity)
  {
    ArgumentNullException.ThrowIfNull(canvas);
    ArgumentNullException.ThrowIfNull(document);
    ArgumentNullException.ThrowIfNull(thumbnails);
    var pixelSize = new SKSizeI((int)Math.Ceiling(box.Width), (int)Math.Ceiling(box.Height));
    if (pixelSize.Width <= 0 || pixelSize.Height <= 0)
    {
      return;
    }

    using (var background = new SKPaint { Style = SKPaintStyle.Fill, Color = VectorMinimapDefaults.BackgroundColor })
    {
      canvas.DrawRect(box, background);
    }

    canvas.Save();
    canvas.ClipRect(box);
    canvas.DrawImage(thumbnails.GetOrRender(document, pixelSize), box, new SKSamplingOptions(SKFilterMode.Linear));

    if (canvasViewSize.Width > 0 && canvasViewSize.Height > 0)
    {
      using var path = new SKPath();
      path.AddPoly(VectorMinimapLayout.VisibleQuad(state, canvasViewSize, document.Bounds, box), close: true);
      using var fill = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill, Color = VectorMinimapDefaults.VisibleAreaFillColor };
      using var stroke = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, Color = VectorMinimapDefaults.VisibleAreaStrokeColor, StrokeWidth = VectorMinimapDefaults.VisibleAreaStrokeWidth * pixelDensity };
      canvas.DrawPath(path, fill);
      canvas.DrawPath(path, stroke);
    }

    canvas.Restore();
    using var frame = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, Color = VectorMinimapDefaults.FrameColor, StrokeWidth = VectorMinimapDefaults.FrameWidth * pixelDensity };
    canvas.DrawRect(box, frame);
  }
}
