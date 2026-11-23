using CodeSoupCafe.Maui.Graphics;
using CodeSoupCafe.Maui.Graphics.Vector;
using SkiaSharp;

namespace CodeSoupCafe.Maui.Tests.Graphics.Vector;

public class VectorViewportMathTests
{
  private const float Tolerance = 0.01f;
  private static readonly SKRect Picture = new(0, 0, 100, 50);
  private static readonly SKSize View = new(400, 400);
  private static readonly VectorScaleLimits Limits = VectorScaleLimits.Default;

  [Fact]
  public void Fit_DrawsLikeFitMatrix()
  {
    var matrix = VectorViewportMath.ToMatrix(VectorViewportMath.Fit(Picture), View, Picture);

    matrix.Values.Should().Equal(FitMatrix.MaxScaleCentered(400, 400, Picture).Values);
  }

  [Fact]
  public void FromMatrix_ReadsBackTheState()
  {
    var state = new VectorViewportState(2.5, 30, 20, 30);

    var readBack = VectorViewportMath.FromMatrix(VectorViewportMath.ToMatrix(state, View, Picture), View, Picture);

    readBack.Scale.Should().BeApproximately(2.5, Tolerance);
    readBack.CenterX.Should().BeApproximately(30, Tolerance);
    readBack.CenterY.Should().BeApproximately(20, Tolerance);
    readBack.Rotation.Should().BeApproximately(30, Tolerance);
  }

  [Fact]
  public void PointMapping_RoundTrips()
  {
    var state = new VectorViewportState(3, 40, 10, 45);
    var picturePoint = new SKPoint(42, 17);

    var viewPoint = VectorViewportMath.PictureToView(picturePoint, state, View, Picture);
    var back = VectorViewportMath.ViewToPicture(viewPoint, state, View, Picture);

    back.X.Should().BeApproximately(42, Tolerance);
    back.Y.Should().BeApproximately(17, Tolerance);
  }

  [Fact]
  public void ZoomAt_KeepsThePivotPointInPlace()
  {
    var start = VectorViewportMath.Fit(Picture);
    var pivot = new SKPoint(300, 220);
    var underPivot = VectorViewportMath.ViewToPicture(pivot, start, View, Picture);

    var zoomed = VectorViewportMath.ZoomAt(start, 2, pivot, View, Picture, Limits);

    zoomed.Scale.Should().BeApproximately(2, Tolerance);
    var after = VectorViewportMath.PictureToView(underPivot, zoomed, View, Picture);
    after.X.Should().BeApproximately(pivot.X, Tolerance);
    after.Y.Should().BeApproximately(pivot.Y, Tolerance);
  }

  [Fact]
  public void ZoomAt_StopsAtTheMaximumAndKeepsThePivot()
  {
    var start = VectorViewportMath.Fit(Picture);
    var pivot = new SKPoint(210, 205);
    var underPivot = VectorViewportMath.ViewToPicture(pivot, start, View, Picture);

    var zoomed = VectorViewportMath.ZoomAt(start, 1000, pivot, View, Picture, Limits);

    zoomed.Scale.Should().Be(VectorScaleLimits.DefaultMaximum);
    var after = VectorViewportMath.PictureToView(underPivot, zoomed, View, Picture);
    after.X.Should().BeApproximately(pivot.X, 0.1f);
    after.Y.Should().BeApproximately(pivot.Y, 0.1f);
  }

  [Fact]
  public void ZoomAt_StopsAtTheMinimum()
  {
    var zoomed = VectorViewportMath.ZoomAt(VectorViewportMath.Fit(Picture), 0.1, new SKPoint(200, 200), View, Picture, Limits);

    zoomed.Scale.Should().Be(VectorScaleLimits.DefaultMinimum);
  }

  [Fact]
  public void Pan_MovesTheContentWithTheFinger()
  {
    var start = new VectorViewportState(4, 50, 25, 0);
    var finger = new SKPoint(200, 200);
    var underFinger = VectorViewportMath.ViewToPicture(finger, start, View, Picture);

    var panned = VectorViewportMath.Pan(start, new SKPoint(30, -20), View, Picture, Limits);

    var after = VectorViewportMath.PictureToView(underFinger, panned, View, Picture);
    after.X.Should().BeApproximately(230, Tolerance);
    after.Y.Should().BeApproximately(180, Tolerance);
  }

  [Fact]
  public void Pan_KeepsTheCenterInsideThePicture()
  {
    var panned = VectorViewportMath.Pan(new VectorViewportState(4, 50, 25, 0), new SKPoint(-100000, 100000), View, Picture, Limits);

    panned.CenterX.Should().Be(Picture.Right);
    panned.CenterY.Should().Be(Picture.Top);
  }

  [Fact]
  public void Rotate_QuarterTurnMovesRightOfCenterToBelowCenter()
  {
    var start = VectorViewportMath.Fit(Picture);
    var rightOfCenter = new SKPoint(Picture.MidX + 10, Picture.MidY);

    var rotated = VectorViewportMath.Rotate(start, 90, new SKPoint(200, 200), View, Picture, Limits);

    rotated.Rotation.Should().BeApproximately(90, Tolerance);
    var viewPoint = VectorViewportMath.PictureToView(rightOfCenter, rotated, View, Picture);
    viewPoint.X.Should().BeApproximately(200, Tolerance);
    viewPoint.Y.Should().BeGreaterThan(200);
  }

  [Fact]
  public void ZoomToRect_CentersAndFitsTheRect()
  {
    var target = new SKRect(10, 10, 30, 20);

    var state = VectorViewportMath.ZoomToRect(VectorViewportMath.Fit(Picture), target, View, Picture, Limits);

    state.CenterX.Should().BeApproximately(20, Tolerance);
    state.CenterY.Should().BeApproximately(15, Tolerance);
    var topLeft = VectorViewportMath.PictureToView(new SKPoint(target.Left, target.Top), state, View, Picture);
    var bottomRight = VectorViewportMath.PictureToView(new SKPoint(target.Right, target.Bottom), state, View, Picture);
    (bottomRight.X - topLeft.X).Should().BeApproximately(400, Tolerance);
    topLeft.Y.Should().BeGreaterThanOrEqualTo(0);
    bottomRight.Y.Should().BeLessThanOrEqualTo(400);
  }

  [Fact]
  public void VisibleCorners_AtFitCoverTheWideAxis()
  {
    var corners = VectorViewportMath.VisibleCorners(VectorViewportMath.Fit(Picture), View, Picture);

    corners[0].X.Should().BeApproximately(0, Tolerance);
    corners[2].X.Should().BeApproximately(100, Tolerance);
    corners[0].Y.Should().BeApproximately(-25, Tolerance);
    corners[2].Y.Should().BeApproximately(75, Tolerance);
  }

  [Fact]
  public void Viewport_ApplySetsAllValues()
  {
    var viewport = new VectorViewport();

    viewport.Apply(new VectorViewportState(2, 3, 4, 5));

    viewport.State.Should().Be(new VectorViewportState(2, 3, 4, 5));
  }
}
