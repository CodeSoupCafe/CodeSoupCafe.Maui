using CodeSoupCafe.Maui.Graphics.Vector;
using SkiaSharp;

namespace CodeSoupCafe.Maui.Tests.Graphics.Vector;

public class VectorMinimapTests
{
  private const float Tolerance = 0.01f;

  // The picture is 200 x 100 and the minimap box is 100 x 50, so one minimap pixel is two picture units.
  private static readonly SKRect PictureBounds = SKRect.Create(200, 100);
  private static readonly SKRect Box = SKRect.Create(100, 50);
  private static readonly SKSize CanvasSize = new(200, 100);

  [Fact]
  public void FitBox_KeepsTheAspectAndCenters()
  {
    var box = VectorMinimapLayout.FitBox(PictureBounds, SKRect.Create(100, 100));

    box.Should().Be(new SKRect(0, 25, 100, 75));
  }

  [Fact]
  public void CornerBox_SitsInTheCornerInsideTheMargin()
  {
    var box = VectorMinimapLayout.CornerBox(new SKSize(1000, 800), PictureBounds, VectorMinimapCorner.BottomRight, pixelDensity: 1);

    box.Should().Be(SKRect.Create(1000 - 12 - 140, 800 - 12 - 70, 140, 70));
  }

  [Fact]
  public void CornerBox_ShrinksWithASmallView()
  {
    var box = VectorMinimapLayout.CornerBox(new SKSize(200, 200), PictureBounds, VectorMinimapCorner.TopLeft, pixelDensity: 1);

    AssertPoint(box.Location, 12, 12);
    box.Width.Should().BeApproximately(60, Tolerance);
    box.Height.Should().BeApproximately(30, Tolerance);
  }

  [Fact]
  public void VisibleQuad_AtFit_IsTheWholeBox()
  {
    var quad = VectorMinimapLayout.VisibleQuad(VectorViewportMath.Fit(PictureBounds), CanvasSize, PictureBounds, Box);

    AssertPoint(quad[0], 0, 0);
    AssertPoint(quad[2], 100, 50);
  }

  [Fact]
  public void VisibleQuad_AtScaleTwo_IsTheCenterHalf()
  {
    var quad = VectorMinimapLayout.VisibleQuad(new VectorViewportState(2, 100, 50, 0), CanvasSize, PictureBounds, Box);

    AssertPoint(quad[0], 25, 12.5f);
    AssertPoint(quad[2], 75, 37.5f);
  }

  [Fact]
  public void Tap_CentersThere()
  {
    var viewport = FittedViewport();
    var interaction = new VectorMinimapInteraction();

    interaction.Press(1, new SKPoint(75, 25), Target(viewport)).Should().BeTrue();
    interaction.Release(1, new SKPoint(75, 25), Target(viewport));

    viewport.CenterX.Should().BeApproximately(150, Tolerance);
    viewport.CenterY.Should().BeApproximately(50, Tolerance);
    interaction.IsActive.Should().BeFalse();
  }

  [Fact]
  public void DragInsideTheVisibleArea_PansByThePictureDelta()
  {
    var viewport = new VectorViewport();
    viewport.Apply(new VectorViewportState(2, 100, 50, 0));
    var interaction = new VectorMinimapInteraction();

    interaction.Press(1, new SKPoint(50, 25), Target(viewport));
    interaction.Move(1, new SKPoint(60, 25), Target(viewport));
    interaction.Release(1, new SKPoint(60, 25), Target(viewport));

    viewport.CenterX.Should().BeApproximately(120, Tolerance);
    viewport.CenterY.Should().BeApproximately(50, Tolerance);
    viewport.Scale.Should().BeApproximately(2, Tolerance);
  }

  [Fact]
  public void DragOutsideTheVisibleArea_DoesNotMoveTheViewport()
  {
    var viewport = new VectorViewport();
    viewport.Apply(new VectorViewportState(2, 100, 50, 0));
    var interaction = new VectorMinimapInteraction();

    interaction.Press(1, new SKPoint(5, 5), Target(viewport));
    interaction.Move(1, new SKPoint(20, 5), Target(viewport));
    interaction.Release(1, new SKPoint(20, 5), Target(viewport));

    viewport.CenterX.Should().BeApproximately(100, Tolerance);
    viewport.CenterY.Should().BeApproximately(50, Tolerance);
  }

  [Fact]
  public void PressOutsideTheBox_IsNotTaken()
  {
    var viewport = FittedViewport();
    var interaction = new VectorMinimapInteraction();

    interaction.Press(1, new SKPoint(150, 25), Target(viewport)).Should().BeFalse();

    interaction.IsActive.Should().BeFalse();
    viewport.IsGestureActive.Should().BeFalse();
  }

  [Fact]
  public void OutsideWriteDuringADrag_AppliesOnRelease()
  {
    var viewport = FittedViewport();
    var interaction = new VectorMinimapInteraction();

    interaction.Press(1, new SKPoint(50, 25), Target(viewport));
    viewport.Apply(new VectorViewportState(4, 30, 30, 0));
    viewport.Scale.Should().BeApproximately(1, Tolerance);
    interaction.Move(1, new SKPoint(70, 25), Target(viewport));
    interaction.Release(1, new SKPoint(70, 25), Target(viewport));

    viewport.State.Should().Be(new VectorViewportState(4, 30, 30, 0));
  }

  [Fact]
  public void Cancel_EndsTheLease()
  {
    var viewport = FittedViewport();
    var interaction = new VectorMinimapInteraction();

    interaction.Press(1, new SKPoint(50, 25), Target(viewport));
    interaction.Cancel();

    viewport.IsGestureActive.Should().BeFalse();
    interaction.OwnsPointer(1).Should().BeFalse();
  }

  [Fact]
  public async Task ThumbnailCache_ReusesTheImageForTheSameKey()
  {
    var document = await LoadAsync();
    var cache = new VectorThumbnailCache();

    var first = cache.GetOrRender(document, new SKSizeI(40, 20));
    var second = cache.GetOrRender(document, new SKSizeI(40, 20));
    var resized = cache.GetOrRender(document, new SKSizeI(80, 40));

    second.Should().BeSameAs(first);
    resized.Should().NotBeSameAs(first);
    resized.Width.Should().Be(80);
    cache.Clear();
  }

  [Fact]
  public async Task ThumbnailCache_DrawsThePictureFitted()
  {
    var document = await LoadAsync();
    var cache = new VectorThumbnailCache();

    var image = cache.GetOrRender(document, new SKSizeI(40, 20));
    using var bitmap = SKBitmap.FromImage(image);

    bitmap.GetPixel(10, 10).Should().Be(new SKColor(0x33, 0x66, 0x99));
    bitmap.GetPixel(30, 10).Alpha.Should().Be(0);
    cache.Clear();
  }

  private static VectorViewport FittedViewport()
  {
    var viewport = new VectorViewport();
    viewport.Apply(VectorViewportMath.Fit(PictureBounds));
    return viewport;
  }

  private static VectorMinimapTarget Target(VectorViewport viewport) => new(viewport, PictureBounds, Box, CanvasSize, PixelDensity: 1);

  // The left half is blue; the right half is empty.
  private static Task<VectorDocument> LoadAsync() =>
    SvgVectorSource.FromMarkup(
      "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 200 100\">" +
      "<rect id=\"left\" x=\"0\" y=\"0\" width=\"100\" height=\"100\" fill=\"#336699\"/>" +
      "</svg>").LoadAsync(CancellationToken.None);

  private static void AssertPoint(SKPoint point, float x, float y)
  {
    point.X.Should().BeApproximately(x, Tolerance);
    point.Y.Should().BeApproximately(y, Tolerance);
  }
}
