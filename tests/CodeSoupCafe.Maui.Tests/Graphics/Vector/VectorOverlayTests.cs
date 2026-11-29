using CodeSoupCafe.Maui.Drawing.Commands;
using CodeSoupCafe.Maui.Graphics.Vector;
using SkiaSharp;

namespace CodeSoupCafe.Maui.Tests.Graphics.Vector;

public class VectorOverlayTests
{
  // The view is 200 x 200 pixels and the picture is 100 x 100, so the fit is 2 pixels per unit.
  private static readonly SKImageInfo Info = new(200, 200);

  private const string Shapes =
    "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 100 100\">" +
    "<rect id=\"box\" x=\"0\" y=\"0\" width=\"50\" height=\"100\" fill=\"#336699\"/>" +
    "</svg>";

  [Fact]
  public void EffectiveSpacing_DoublesUntilLinesAreFarEnoughApart()
  {
    GridOverlay.EffectiveSpacing(10, pixelsPerUnit: 0.2, minimumGapPixels: 8).Should().Be(40);
    GridOverlay.EffectiveSpacing(10, pixelsPerUnit: 2, minimumGapPixels: 8).Should().Be(10);
  }

  [Fact]
  public void EffectiveSpacing_IsZeroForABadSpacing()
  {
    GridOverlay.EffectiveSpacing(0, pixelsPerUnit: 2, minimumGapPixels: 8).Should().Be(0);
    GridOverlay.EffectiveSpacing(double.NaN, pixelsPerUnit: 2, minimumGapPixels: 8).Should().Be(0);
    GridOverlay.EffectiveSpacing(10, pixelsPerUnit: 0, minimumGapPixels: 8).Should().Be(0);
  }

  [Fact]
  public async Task SelectionOverlay_OutlinesTheSelectedElement()
  {
    var context = await ContextAsync("box");

    using var bitmap = Draw(new SelectionOverlay(), context);

    bitmap.GetPixel(100, 100).Alpha.Should().BeGreaterThan(0);
    bitmap.GetPixel(50, 100).Alpha.Should().Be(0);
  }

  [Fact]
  public async Task SelectionOverlay_DrawsNothingWithoutASelection()
  {
    var context = await ContextAsync(selectedElementId: null);

    using var bitmap = Draw(new SelectionOverlay(), context);

    bitmap.GetPixel(100, 100).Alpha.Should().Be(0);
  }

  [Fact]
  public async Task SelectionOverlay_DrawsNothingForAnUnknownId()
  {
    var context = await ContextAsync("missing");

    using var bitmap = Draw(new SelectionOverlay(), context);

    bitmap.GetPixel(100, 100).Alpha.Should().Be(0);
  }

  [Fact]
  public async Task CrosshairOverlay_DrawsAtThePicturePoint()
  {
    var context = await ContextAsync(selectedElementId: null);

    using var bitmap = Draw(new CrosshairOverlay { Crosshair = new SetCrossHairCommand(new SKPoint(25, 25), 20, 20) }, context);

    bitmap.GetPixel(50, 50).Alpha.Should().BeGreaterThan(0);
    bitmap.GetPixel(58, 50).Alpha.Should().BeGreaterThan(0);
    bitmap.GetPixel(58, 58).Alpha.Should().Be(0);
  }

  [Fact]
  public async Task GridOverlay_DrawsLinesAtTheSpacing()
  {
    var context = await ContextAsync(selectedElementId: null);

    using var bitmap = Draw(new GridOverlay { Spacing = 25, Color = SKColors.Black }, context);

    bitmap.GetPixel(50, 75).Alpha.Should().BeGreaterThan(0);
    bitmap.GetPixel(75, 75).Alpha.Should().Be(0);
  }

  private static async Task<VectorDrawContext> ContextAsync(string? selectedElementId)
  {
    var document = await SvgVectorSource.FromMarkup(Shapes).LoadAsync(CancellationToken.None);
    var state = VectorViewportMath.Fit(document.Bounds);
    var viewSize = new SKSize(Info.Width, Info.Height);
    return new VectorDrawContext(document, state, VectorViewportMath.ToMatrix(state, viewSize, document.Bounds), viewSize, PixelDensity: 1, selectedElementId);
  }

  private static SKBitmap Draw(IVectorOverlay overlay, VectorDrawContext context)
  {
    using var surface = SKSurface.Create(Info);
    surface.Canvas.Clear(SKColors.Transparent);
    overlay.Draw(surface.Canvas, context);
    using var image = surface.Snapshot();
    return SKBitmap.FromImage(image);
  }
}
