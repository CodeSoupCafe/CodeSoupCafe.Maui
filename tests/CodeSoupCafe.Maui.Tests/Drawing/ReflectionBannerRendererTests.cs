using System.Text;
using CodeSoupCafe.Maui.Drawing;
using CodeSoupCafe.Maui.Graphics;
using SkiaSharp;

namespace CodeSoupCafe.Maui.Tests.Drawing;

public class ReflectionBannerRendererTests
{
  // A 200 x 100 canvas puts the surface line at y 75 and a square mascot at x 0 to 67, y 8 to 75.
  private const int Width = 200;
  private const int Height = 100;
  private const int MascotCenterX = 33;
  private const string RedSquare = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 10 10\"><rect width=\"10\" height=\"10\" fill=\"#ff0000\"/></svg>";

  private static readonly ReflectionBannerStyle Style = new("Hi", SKColors.White, 0, false, SKColors.LightBlue, 200, 2, 0);

  [Fact]
  public void ProgressZero_DrawsNothing()
  {
    using var bitmap = Render(0);

    bitmap.Pixels.Should().OnlyContain(pixel => pixel.Alpha == 0, "the intro starts from an empty header");
  }

  [Fact]
  public void ProgressOne_DrawsTheMascotAboveTheSurface()
  {
    using var bitmap = Render(1);
    var pixel = bitmap.GetPixel(MascotCenterX, 60);

    pixel.Alpha.Should().Be(255);
    pixel.Red.Should().BeGreaterThan(240);
    pixel.Green.Should().BeLessThan(20, "the resting frame has no white wash");
  }

  [Fact]
  public void ProgressOne_DrawsTheReflectionDownToTheBottom()
  {
    using var bitmap = Render(1);

    bitmap.GetPixel(MascotCenterX, 78).Alpha.Should().BeGreaterThan(0);
    bitmap.GetPixel(MascotCenterX, Height - 1).Alpha.Should().BeGreaterThan(0);
  }

  [Fact]
  public void EarlyReveal_ShowsOnlyTheTopOfTheReflection()
  {
    using var revealing = Render(0.45f);
    using var resting = Render(1);

    resting.GetPixel(MascotCenterX, Height - 1).Alpha.Should().BeGreaterThan(60);
    revealing.GetPixel(MascotCenterX, Height - 1).Alpha.Should().BeLessThan(10, "only the faint glow halo reaches the bottom before the reveal edge does");
  }

  [Fact]
  public void EarlyProgress_WashesTheMascotTowardWhite()
  {
    using var bitmap = Render(0.3f);

    bitmap.GetPixel(MascotCenterX, 60).Green.Should().BeGreaterThan(100);
  }

  [Fact]
  public void GlowPeak_LightsTheAreaAroundTheMascot()
  {
    using var glowing = Render(0.2f);
    using var resting = Render(1);

    glowing.GetPixel(70, 40).Alpha.Should().BeGreaterThan(0);
    resting.GetPixel(70, 40).Alpha.Should().Be(0, "the halo is gone at rest");
  }

  [Fact]
  public void TextOnly_ProgressOne_DrawsTheTextAboveTheSurface()
  {
    using var bitmap = new SKBitmap(new SKImageInfo(Width, Height, SKColorType.Rgba8888, SKAlphaType.Premul));
    using var canvas = new SKCanvas(bitmap);

    ReflectionBannerRenderer.Draw(canvas, bitmap.Info, Style with { CenterText = true }, null, 1);

    bitmap.Pixels.Where((pixel, index) => index / Width < 75 && pixel.Alpha > 0).Should().NotBeEmpty();
  }

  [Fact]
  public void TextOnly_WideCanvas_KeepsTheTextUnderTheTopMargin()
  {
    const int wideWidth = 1000;
    using var bitmap = new SKBitmap(new SKImageInfo(wideWidth, Height, SKColorType.Rgba8888, SKAlphaType.Premul));
    using var canvas = new SKCanvas(bitmap);

    ReflectionBannerRenderer.Draw(canvas, bitmap.Info, Style with { Text = "Free Friend" }, null, 1);

    bitmap.Pixels.Where((pixel, index) => index / wideWidth < 7 && pixel.Alpha > 0).Should().BeEmpty("a wide banner fits the text to its height, not only its width");
    bitmap.Pixels.Where((pixel, index) => index / wideWidth < 75 && pixel.Alpha > 0).Should().NotBeEmpty();
  }

  private static SKBitmap Render(float progress)
  {
    var bitmap = new SKBitmap(new SKImageInfo(Width, Height, SKColorType.Rgba8888, SKAlphaType.Premul));
    using var canvas = new SKCanvas(bitmap);
    var mascot = SvgPictureCache.GetOrParse(Encoding.UTF8.GetBytes(RedSquare));
    ReflectionBannerRenderer.Draw(canvas, bitmap.Info, Style, mascot, progress);
    return bitmap;
  }
}
