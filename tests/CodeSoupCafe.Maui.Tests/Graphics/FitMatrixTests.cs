using CodeSoupCafe.Maui.Graphics;
using SkiaSharp;

namespace CodeSoupCafe.Maui.Tests.Graphics;

public class FitMatrixTests
{
  [Fact]
  public void SquareBoundsInSquareSurface_FillTheSurface()
  {
    var matrix = FitMatrix.MaxScaleCentered(96, 96, new SKRect(0, 0, 24, 24));

    matrix.MapPoint(0, 0).Should().Be(new SKPoint(0, 0));
    matrix.MapPoint(24, 24).Should().Be(new SKPoint(96, 96));
  }

  [Fact]
  public void OffsetBounds_AreCentered()
  {
    var matrix = FitMatrix.MaxScaleCentered(100, 100, new SKRect(50, 50, 60, 60));

    matrix.MapPoint(55, 55).Should().Be(new SKPoint(50, 50));
  }

  [Fact]
  public void TallBounds_ScaleByTheirHeight()
  {
    var matrix = FitMatrix.MaxScaleCentered(100, 100, new SKRect(0, 0, 10, 20));

    matrix.MapPoint(5, 0).Should().Be(new SKPoint(50, 0));
    matrix.MapPoint(5, 20).Should().Be(new SKPoint(50, 100));
  }

  [Fact]
  public void TallBoundsOnNarrowerSurface_FitByWidth()
  {
    // Body with arms out (60 x 100) on a folded phone (300 x 900): height-first scaling would cut off both hands.
    var matrix = FitMatrix.MaxScaleCentered(300, 900, new SKRect(0, 0, 60, 100));

    matrix.MapPoint(0, 50).Should().Be(new SKPoint(0, 450));
    matrix.MapPoint(60, 50).Should().Be(new SKPoint(300, 450));
  }

  // BurnCalc counts burn pixels per region on a 25 x 50 grid; any part outside the grid is not counted.
  [Theory]
  [InlineData(10, 40)]
  [InlineData(30, 40)]
  [InlineData(40, 40)]
  [InlineData(80, 20)]
  [InlineData(5, 90)]
  public void RegionOfAnyShape_StaysInsideTheCalculationGrid(float regionWidth, float regionHeight)
  {
    var region = new SKRect(100, 200, 100 + regionWidth, 200 + regionHeight);

    var mapped = FitMatrix.MaxScaleCentered(25, 50, region).MapRect(region);

    mapped.Left.Should().BeGreaterThanOrEqualTo(-0.001f);
    mapped.Top.Should().BeGreaterThanOrEqualTo(-0.001f);
    mapped.Right.Should().BeLessThanOrEqualTo(25.001f);
    mapped.Bottom.Should().BeLessThanOrEqualTo(50.001f);
    (mapped.Width >= 24.999f || mapped.Height >= 49.999f).Should().BeTrue("the region fills the grid on one axis");
  }

  [Fact]
  public void WideBoundsOnTallerSurface_FitByHeight()
  {
    var matrix = FitMatrix.MaxScaleCentered(900, 300, new SKRect(0, 0, 100, 60));

    matrix.MapPoint(50, 0).Should().Be(new SKPoint(450, 0));
    matrix.MapPoint(50, 60).Should().Be(new SKPoint(450, 300));
  }
}
