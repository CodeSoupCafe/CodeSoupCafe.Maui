namespace CodeSoupCafe.Maui.Infrastructure.Extensions
{
  using global::Microsoft.Maui;
  using global::Microsoft.Maui.Controls;
  using global::Microsoft.Maui.Graphics;
  using SkiaSharp;
  using SkiaSharp.Views.Maui;
  using SkiaSharp.Views.Maui.Controls;
  using System;

  public static class LibraryExtensions
  {
    public enum PaintType
    {
      BasePaint,
      ClearPaint,
      FillPaint,
      HighlightPaint,
      RegionPaint
    }

    public static SKPaint BackgroundPaint => new SKPaint
    {
      Style = SKPaintStyle.Fill,
      Color = SKColors.Black.WithAlpha(50),
    };

    public static SKPaint BasePaint => new SKPaint
    {
      Style = SKPaintStyle.Stroke,
      Color = SKColors.Black,
      StrokeWidth = 3,
      StrokeCap = SKStrokeCap.Round,
      StrokeJoin = SKStrokeJoin.Round,
      IsAntialias = true
    };

    public static SKPaint ClearPaint => new SKPaint
    {
      Style = SKPaintStyle.Stroke,
      BlendMode = SKBlendMode.DstOut,
      //MaskFilter = SKMaskFilter.CreateClip(255, 255),
      Color = SKColors.Red,
      StrokeWidth = 15,
      StrokeCap = SKStrokeCap.Round,
      StrokeJoin = SKStrokeJoin.Round
    };

    public static SKPaint FillPaint => new SKPaint
    {
      Style = SKPaintStyle.Stroke,
      Color = SKColors.Black,
      StrokeWidth = 15,
      StrokeCap = SKStrokeCap.Round,
      StrokeJoin = SKStrokeJoin.Round
    };

    public static SKPaint HighlightPaint => new SKPaint
    {
      PathEffect = SKPathEffect.CreateDash(new[] { 20f, 30f }, 30),
      Style = SKPaintStyle.Stroke,
      Color = SKColors.Blue,
      StrokeWidth = 25,
      StrokeCap = SKStrokeCap.Round,
      StrokeJoin = SKStrokeJoin.Round,
      IsAntialias = true
    };

    public static SKPaint RegionPaint => new SKPaint
    {
      PathEffect = SKPathEffect.CreateDash(new[] { 10f, 20f }, 30),
      Style = SKPaintStyle.Stroke,
      Color = SKColors.White,
      StrokeWidth = 5,
      StrokeCap = SKStrokeCap.Round,
      StrokeJoin = SKStrokeJoin.Round,
      IsAntialias = true
    };

    public static SKMatrix MaxScaleCentered(this SKCanvas canvas,
      int width,
      int height,
      SKRect bounds,
      float imageX = 0,
      float imageY = 0,
      float imageScale = 1)
    {
      var fitMatrix = CreateMaxScaleCenteredMatrix(width, height, bounds, imageX, imageY, imageScale);

      canvas.Concat(ref fitMatrix);

      return canvas.TotalMatrix;
    }

    /// <summary>Matrix that fits <paramref name="bounds"/> inside a width x height surface and centers it, without touching a canvas.</summary>
    public static SKMatrix CreateMaxScaleCenteredMatrix(
      int width,
      int height,
      SKRect bounds,
      float imageX = 0,
      float imageY = 0,
      float imageScale = 1) =>
      global::CodeSoupCafe.Maui.Graphics.FitMatrix.MaxScaleCentered(width, height, bounds, imageX, imageY, imageScale);

    public static Action<object, SKPaintSurfaceEventArgs> DrawShadowText(
        string textToDraw,
        Color? textColor = null,
        int textSize = 0,
        bool centerText = true,
        Color? blurTextColor = null,
        byte horizontalBlurSize = 0x50,
        float overallBlurSize = 15,
        float blurSkewX = 0)
    {
      var style = new global::CodeSoupCafe.Maui.Drawing.ReflectionBannerStyle(
        textToDraw,
        textColor?.ToSKColor() ?? SKColors.WhiteSmoke,
        textSize,
        centerText,
        blurTextColor?.ToSKColor() ?? SKColors.WhiteSmoke,
        horizontalBlurSize,
        overallBlurSize,
        blurSkewX);

      // The resting frame of the banner renderer, with no mascot.
      return (_, args) => global::CodeSoupCafe.Maui.Drawing.ReflectionBannerRenderer.Draw(args.Surface.Canvas, args.Info, style, null, 1);
    }
  }
}