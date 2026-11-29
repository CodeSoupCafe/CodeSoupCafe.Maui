namespace CodeSoupCafe.Maui.Graphics;

using SkiaSharp;

/// <summary>Matrices that fit drawing bounds into a surface. The math comes from burn-calc LibraryExtensions.</summary>
public static class FitMatrix
{
  /// <summary>Scales the bounds as large as both the surface width and height allow, and centers them.</summary>
  public static SKMatrix MaxScaleCentered(int width, int height, SKRect bounds, float offsetX = 0, float offsetY = 0, float scale = 1)
  {
    var ratio = MaxScaleRatio(width, height, bounds);

    var matrix = SKMatrix.CreateTranslation(width / 2f, height / 2f)
      .PreConcat(SKMatrix.CreateScale(ratio, ratio))
      .PreConcat(SKMatrix.CreateTranslation(-bounds.MidX + offsetX, -bounds.MidY + offsetY));

    return scale == 1 ? matrix : matrix.PreConcat(SKMatrix.CreateScale(scale, scale));
  }

  /// <summary>Surface pixels per bounds unit when the bounds fit. The smaller axis ratio wins, so a wide chart on a narrow screen fits by width.</summary>
  public static float MaxScaleRatio(float width, float height, SKRect bounds) => Math.Min(width / bounds.Width, height / bounds.Height);
}
