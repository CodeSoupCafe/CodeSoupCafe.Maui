namespace CodeSoupCafe.Maui.Graphics;

using SkiaSharp;

/// <summary>Matrices that fit drawing bounds into a surface. The math comes from burn-calc LibraryExtensions.</summary>
public static class FitMatrix
{
  /// <summary>Scales the bounds as large as both the surface width and height allow, and centers them.</summary>
  public static SKMatrix MaxScaleCentered(int width, int height, SKRect bounds, float offsetX = 0, float offsetY = 0, float scale = 1)
  {
    // The smaller axis ratio wins, so a wide chart on a narrow screen fits by width.
    var ratio = Math.Min((float)width / bounds.Width, (float)height / bounds.Height);

    var matrix = SKMatrix.CreateTranslation(width / 2f, height / 2f)
      .PreConcat(SKMatrix.CreateScale(ratio, ratio))
      .PreConcat(SKMatrix.CreateTranslation(-bounds.MidX + offsetX, -bounds.MidY + offsetY));

    return scale == 1 ? matrix : matrix.PreConcat(SKMatrix.CreateScale(scale, scale));
  }
}
