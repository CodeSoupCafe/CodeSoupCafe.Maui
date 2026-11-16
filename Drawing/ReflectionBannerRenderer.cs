namespace CodeSoupCafe.Maui.Drawing;

using SkiaSharp;

/// <summary>How the banner text and its reflection look. A TextSize of 0 fits the text to the free width. TextSlide is the intro slide in pixels; 0 keeps the text still.</summary>
public sealed record ReflectionBannerStyle(
  string? Text,
  SKColor TextColor,
  float TextSize,
  bool CenterText,
  SKColor ReflectionColor,
  byte ReflectionOpacity,
  float ReflectionBlur,
  float ReflectionSkewX,
  float TextSlide = 0);

/// <summary>Draws an optional mascot and a title on a surface line, with a blurred mirror under both. Intro progress drives the fade-in.</summary>
public static class ReflectionBannerRenderer
{
  private const float SurfaceRatio = 0.75f;
  private const float MirrorScale = 0.9f;
  private const float FitWidthRatio = 0.9f;
  private const float MeasureTextSize = 12f;
  // The free band over the mascot and the text, so neither touches the top edge.
  private const float TopMarginRatio = 0.08f;
  private const float MascotGapRatio = 0.45f;
  private const float MascotTextSizeRatio = 0.7f;
  private const float GlowBlurRatio = 0.12f;
  private const byte GlowPeakAlpha = 220;
  private const float RevealFeatherRatio = 0.15f;

  public static void Draw(SKCanvas canvas, SKImageInfo info, ReflectionBannerStyle style, SKPicture? mascot, float introProgress)
  {
    ArgumentNullException.ThrowIfNull(canvas);
    ArgumentNullException.ThrowIfNull(style);
    canvas.Clear();

    var surfaceY = info.Height * SurfaceRatio;
    var mascotRect = mascot is { CullRect: { Width: > 0, Height: > 0 } } ? MascotRect(mascot.CullRect, info.Height, surfaceY) : SKRect.Empty;
    var figures = new Figures(mascot, mascotRect, style.Text, surfaceY);
    using var font = new SKFont(SKTypeface.Default) { Edging = SKFontEdging.Antialias };
    // The text starts left of its place and slides right as it fades in. Its glow and reflection move with it.
    figures.TextX = LayoutText(info, style, mascotRect, font) - style.TextSlide * ReflectionIntroTimeline.TextSlide(introProgress);

    DrawGlow(canvas, info, figures, font, ReflectionIntroTimeline.Glow(introProgress));
    DrawContent(canvas, figures, font, style.TextColor, ReflectionIntroTimeline.ContentOpacity(introProgress), ReflectionIntroTimeline.Wash(introProgress));
    DrawReflection(canvas, info, style, figures, font, ReflectionIntroTimeline.Reveal(introProgress));
  }

  // The feet stand on the surface line, so the mascot fills the band above it.
  private static SKRect MascotRect(SKRect cull, float height, float surfaceY)
  {
    var top = height * TopMarginRatio;
    var mascotHeight = surfaceY - top;
    return new SKRect(0, top, mascotHeight * cull.Width / cull.Height, surfaceY);
  }

  // Sets the font size and returns the text x. The text takes the width to the right of the mascot and stays under the top margin.
  private static float LayoutText(SKImageInfo info, ReflectionBannerStyle style, SKRect mascotRect, SKFont font)
  {
    if (string.IsNullOrEmpty(style.Text))
    {
      return 0;
    }

    var textLeft = mascotRect.IsEmpty ? 0 : mascotRect.Right + mascotRect.Width * MascotGapRatio;
    var textWidth = Math.Max(1, info.Width - textLeft);
    font.Size = MeasureTextSize;
    var widthFittedSize = MeasureTextSize * FitWidthRatio * textWidth / font.MeasureText(style.Text, out var measured);
    var bandHeight = info.Height * (SurfaceRatio - TopMarginRatio);
    var fittedSize = measured.Top < 0 ? Math.Min(widthFittedSize, MeasureTextSize * bandHeight / -measured.Top) : widthFittedSize;
    var mascotCappedSize = mascotRect.IsEmpty ? fittedSize : Math.Min(fittedSize, mascotRect.Height * MascotTextSizeRatio);
    font.Size = style.TextSize > 0 ? style.TextSize : mascotCappedSize;
    font.MeasureText(style.Text, out var bounds);
    return style.CenterText ? textLeft + textWidth / 2 - bounds.MidX : textLeft;
  }

  private static void DrawGlow(SKCanvas canvas, SKImageInfo info, Figures figures, SKFont font, float glow)
  {
    if (glow <= 0)
    {
      return;
    }

    var sigma = info.Height * GlowBlurRatio;
    using var blur = SKImageFilter.CreateBlur(sigma, sigma);
    using var whiten = SKColorFilter.CreateBlendMode(SKColors.White, SKBlendMode.SrcIn);
    using var halo = SKImageFilter.CreateColorFilter(whiten, blur);
    using var layerPaint = new SKPaint { ImageFilter = halo, Color = SKColors.White.WithAlpha((byte)(GlowPeakAlpha * glow)) };
    canvas.SaveLayer(layerPaint);
    DrawFigures(canvas, figures, font, SKColors.White);
    canvas.Restore();
  }

  // The wash tints the figures toward white while they fade in.
  private static void DrawContent(SKCanvas canvas, Figures figures, SKFont font, SKColor textColor, float opacity, float wash)
  {
    if (opacity <= 0)
    {
      return;
    }

    if (opacity >= 1 && wash <= 0)
    {
      DrawFigures(canvas, figures, font, textColor);
      return;
    }

    using var washFilter = SKColorFilter.CreateBlendMode(SKColors.White.WithAlpha((byte)(255 * wash)), SKBlendMode.SrcATop);
    using var layerPaint = new SKPaint { ColorFilter = washFilter, Color = SKColors.White.WithAlpha((byte)(255 * opacity)) };
    canvas.SaveLayer(layerPaint);
    DrawFigures(canvas, figures, font, textColor);
    canvas.Restore();
  }

  private static void DrawReflection(SKCanvas canvas, SKImageInfo info, ReflectionBannerStyle style, Figures figures, SKFont font, float reveal)
  {
    if (reveal <= 0)
    {
      return;
    }

    canvas.SaveLayer();
    canvas.Save();
    canvas.Scale(1, -MirrorScale, 0, figures.SurfaceY);
    DrawMascotReflection(canvas, style, figures);
    DrawTextReflection(canvas, style, figures, font);
    canvas.Restore();
    ApplyReveal(canvas, info, figures.SurfaceY, reveal);
    canvas.Restore();
  }

  private static void DrawMascotReflection(SKCanvas canvas, ReflectionBannerStyle style, Figures figures)
  {
    if (figures.Mascot is null || figures.MascotRect.IsEmpty)
    {
      return;
    }

    using var blur = SKImageFilter.CreateBlur(style.ReflectionBlur, style.ReflectionBlur);
    using var layerPaint = new SKPaint { ImageFilter = blur };
    canvas.SaveLayer(layerPaint);
    DrawMascot(canvas, figures.Mascot, figures.MascotRect);
    using var fadeShader = SKShader.CreateLinearGradient(
      new SKPoint(0, figures.MascotRect.Top),
      new SKPoint(0, figures.MascotRect.Bottom),
      [SKColors.Black.WithAlpha(0), SKColors.Black.WithAlpha(style.ReflectionOpacity)],
      null,
      SKShaderTileMode.Clamp);
    using var fadePaint = new SKPaint { Shader = fadeShader, BlendMode = SKBlendMode.DstIn };
    canvas.DrawRect(figures.MascotRect, fadePaint);
    canvas.Restore();
  }

  private static void DrawTextReflection(SKCanvas canvas, ReflectionBannerStyle style, Figures figures, SKFont font)
  {
    if (string.IsNullOrEmpty(figures.Text))
    {
      return;
    }

    font.MeasureText(figures.Text, out var bounds);
    bounds.Offset(figures.TextX, figures.SurfaceY);
    using var shader = SKShader.CreateLinearGradient(
      new SKPoint(0, bounds.Top),
      new SKPoint(0, bounds.Bottom),
      [style.ReflectionColor.WithAlpha(0), style.ReflectionColor.WithAlpha(style.ReflectionOpacity)],
      null,
      SKShaderTileMode.Clamp);
    using var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, style.ReflectionBlur);
    using var paint = new SKPaint { Shader = shader, MaskFilter = blur, IsAntialias = true };
    font.SkewX = style.ReflectionSkewX;
    canvas.DrawText(figures.Text, figures.TextX, figures.SurfaceY, font, paint);
    font.SkewX = 0;
  }

  // Keeps the reflection from the surface line down to a soft edge that moves down as reveal grows. Below the edge is cleared.
  private static void ApplyReveal(SKCanvas canvas, SKImageInfo info, float surfaceY, float reveal)
  {
    if (reveal >= 1)
    {
      return;
    }

    var feather = info.Height * RevealFeatherRatio;
    var edge = surfaceY + reveal * (info.Height - surfaceY + feather);
    using var shader = SKShader.CreateLinearGradient(
      new SKPoint(0, edge - feather),
      new SKPoint(0, edge),
      [SKColors.Black, SKColors.Transparent],
      null,
      SKShaderTileMode.Clamp);
    using var fadePaint = new SKPaint { Shader = shader, BlendMode = SKBlendMode.DstIn };
    canvas.DrawRect(new SKRect(0, 0, info.Width, edge), fadePaint);
    using var clearPaint = new SKPaint { BlendMode = SKBlendMode.Clear };
    canvas.DrawRect(new SKRect(0, edge, info.Width, info.Height), clearPaint);
  }

  private static void DrawFigures(SKCanvas canvas, Figures figures, SKFont font, SKColor textColor)
  {
    if (figures.Mascot is not null && !figures.MascotRect.IsEmpty)
    {
      DrawMascot(canvas, figures.Mascot, figures.MascotRect);
    }

    if (!string.IsNullOrEmpty(figures.Text))
    {
      using var paint = new SKPaint { Color = textColor, IsAntialias = true };
      canvas.DrawText(figures.Text, figures.TextX, figures.SurfaceY, font, paint);
    }
  }

  private static void DrawMascot(SKCanvas canvas, SKPicture mascot, SKRect rect)
  {
    var cull = mascot.CullRect;
    canvas.Save();
    canvas.Translate(rect.Left, rect.Top);
    canvas.Scale(rect.Width / cull.Width, rect.Height / cull.Height);
    canvas.Translate(-cull.Left, -cull.Top);
    canvas.DrawPicture(mascot);
    canvas.Restore();
  }

  private sealed class Figures(SKPicture? mascot, SKRect mascotRect, string? text, float surfaceY)
  {
    public SKPicture? Mascot { get; } = mascot;

    public SKRect MascotRect { get; } = mascotRect;

    public string? Text { get; } = text;

    public float SurfaceY { get; } = surfaceY;

    public float TextX { get; set; }
  }
}
