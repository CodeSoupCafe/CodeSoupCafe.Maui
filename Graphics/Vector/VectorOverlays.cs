namespace CodeSoupCafe.Maui.Graphics.Vector;

using CodeSoupCafe.Maui.Drawing.Commands;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using SkiaSharp;

/// <summary>What an overlay sees for one paint. The canvas is in view pixels; PictureToView maps picture points into it.</summary>
public sealed record VectorDrawContext(VectorDocument Document, VectorViewportState State, SKMatrix PictureToView, SKSize ViewSize, float PixelDensity, string? SelectedElementId)
{
  /// <summary>View pixels per picture unit.</summary>
  public double PixelsPerUnit => Math.Sqrt((PictureToView.ScaleX * PictureToView.ScaleX) + (PictureToView.SkewY * PictureToView.SkewY));

  /// <summary>The four view corners of a picture-space rectangle, so a rotated view draws a rotated outline.</summary>
  public SKPoint[] ToView(SKRect pictureRect) =>
    PictureToView.MapPoints([new SKPoint(pictureRect.Left, pictureRect.Top), new SKPoint(pictureRect.Right, pictureRect.Top), new SKPoint(pictureRect.Right, pictureRect.Bottom), new SKPoint(pictureRect.Left, pictureRect.Bottom)]);
}

/// <summary>Draws over the content after each paint (Decorator over the drawing). An overlay that implements INotifyPropertyChanged redraws the canvas when it changes.</summary>
public interface IVectorOverlay
{
  void Draw(SKCanvas canvas, VectorDrawContext context);
}

public static class VectorOverlayDefaults
{
  public static SKColor AccentColor { get; } = new(0x21, 0x96, 0xF3);

  public static SKColor GridColor { get; } = new(0x90, 0xA4, 0xAE, 0x80);

  /// <summary>The default overlays: the selection outline, so tap select shows what it selected.</summary>
  public static IReadOnlyList<IVectorOverlay> CreateDefaultOverlays() => [new SelectionOverlay()];
}

/// <summary>Outlines the bounds of the selected element. Needs a document with a hit tester.</summary>
public sealed partial class SelectionOverlay : ReactiveObject, IVectorOverlay
{
  [Reactive]
  private SKColor color = VectorOverlayDefaults.AccentColor;

  /// <summary>In device-independent units, so the outline keeps its width at every zoom.</summary>
  [Reactive]
  private float strokeWidth = 2;

  public void Draw(SKCanvas canvas, VectorDrawContext context)
  {
    ArgumentNullException.ThrowIfNull(canvas);
    ArgumentNullException.ThrowIfNull(context);
    if (context.SelectedElementId is not { } elementId || context.Document.HitTester is not { } hitTester || !hitTester.TryGetElementBounds(elementId, out var bounds))
    {
      return;
    }

    using var path = new SKPath();
    path.AddPoly(context.ToView(bounds), close: true);
    using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, Color = Color, StrokeWidth = StrokeWidth * context.PixelDensity };
    canvas.DrawPath(path, paint);
  }
}

/// <summary>A crosshair at a picture point. Crosshair.Point is in picture space; Width and Height are the arm spans in device-independent units. Set a new command to move it.</summary>
public sealed partial class CrosshairOverlay : ReactiveObject, IVectorOverlay
{
  [Reactive]
  private SetCrossHairCommand? crosshair;

  [Reactive]
  private SKColor color = VectorOverlayDefaults.AccentColor;

  [Reactive]
  private float strokeWidth = 1;

  public void Draw(SKCanvas canvas, VectorDrawContext context)
  {
    ArgumentNullException.ThrowIfNull(canvas);
    ArgumentNullException.ThrowIfNull(context);
    if (Crosshair is not { } command)
    {
      return;
    }

    var center = context.PictureToView.MapPoint(command.Point);
    var halfWidth = command.Width * context.PixelDensity / 2f;
    var halfHeight = command.Height * context.PixelDensity / 2f;
    using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, Color = Color, StrokeWidth = StrokeWidth * context.PixelDensity };
    canvas.DrawLine(center.X - halfWidth, center.Y, center.X + halfWidth, center.Y, paint);
    canvas.DrawLine(center.X, center.Y - halfHeight, center.X, center.Y + halfHeight, paint);
  }
}

/// <summary>Grid lines over the picture at a picture-space spacing. When lines get closer than MinimumLineGap, the spacing doubles until they do not.</summary>
public sealed partial class GridOverlay : ReactiveObject, IVectorOverlay
{
  [Reactive]
  private double spacing = 10;

  /// <summary>In device-independent units.</summary>
  [Reactive]
  private float minimumLineGap = 8;

  [Reactive]
  private SKColor color = VectorOverlayDefaults.GridColor;

  [Reactive]
  private float strokeWidth = 1;

  /// <summary>The spacing actually drawn: the given spacing, doubled until two lines are at least the gap apart. Zero when nothing can be drawn.</summary>
  public static double EffectiveSpacing(double spacing, double pixelsPerUnit, double minimumGapPixels)
  {
    if (!double.IsFinite(spacing) || spacing <= 0 || !double.IsFinite(pixelsPerUnit) || pixelsPerUnit <= 0)
    {
      return 0;
    }

    var effective = spacing;
    while (effective * pixelsPerUnit < minimumGapPixels)
    {
      effective *= 2;
    }

    return effective;
  }

  public void Draw(SKCanvas canvas, VectorDrawContext context)
  {
    ArgumentNullException.ThrowIfNull(canvas);
    ArgumentNullException.ThrowIfNull(context);
    var step = EffectiveSpacing(Spacing, context.PixelsPerUnit, MinimumLineGap * context.PixelDensity);
    if (step <= 0 || !TryVisiblePictureArea(context, out var area))
    {
      return;
    }

    using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, Color = Color, StrokeWidth = StrokeWidth * context.PixelDensity };
    var origin = context.Document.Bounds;
    for (var x = origin.Left + (Math.Ceiling((area.Left - origin.Left) / step) * step); x <= area.Right; x += step)
    {
      DrawPictureLine(canvas, context, new SKPoint((float)x, area.Top), new SKPoint((float)x, area.Bottom), paint);
    }

    for (var y = origin.Top + (Math.Ceiling((area.Top - origin.Top) / step) * step); y <= area.Bottom; y += step)
    {
      DrawPictureLine(canvas, context, new SKPoint(area.Left, (float)y), new SKPoint(area.Right, (float)y), paint);
    }
  }

  // Lines are drawn in view space, so the stroke keeps its width at every zoom.
  private static void DrawPictureLine(SKCanvas canvas, VectorDrawContext context, SKPoint start, SKPoint end, SKPaint paint) =>
    canvas.DrawLine(context.PictureToView.MapPoint(start), context.PictureToView.MapPoint(end), paint);

  // The part of the picture that is on screen, so a deep zoom draws only the lines it can show.
  private static bool TryVisiblePictureArea(VectorDrawContext context, out SKRect area)
  {
    area = SKRect.Empty;
    if (!context.PictureToView.TryInvert(out var viewToPicture))
    {
      return false;
    }

    var corners = viewToPicture.MapPoints([new SKPoint(0, 0), new SKPoint(context.ViewSize.Width, 0), new SKPoint(context.ViewSize.Width, context.ViewSize.Height), new SKPoint(0, context.ViewSize.Height)]);
    var visible = new SKRect(corners.Min(point => point.X), corners.Min(point => point.Y), corners.Max(point => point.X), corners.Max(point => point.Y));
    if (!visible.IntersectsWith(context.Document.Bounds))
    {
      return false;
    }

    area = SKRect.Intersect(visible, context.Document.Bounds);
    return !area.IsEmpty;
  }
}
