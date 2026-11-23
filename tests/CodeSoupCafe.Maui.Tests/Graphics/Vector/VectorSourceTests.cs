using System.Text;
using CodeSoupCafe.Maui.Graphics;
using CodeSoupCafe.Maui.Graphics.Vector;
using Microsoft.Maui.Graphics;
using SkiaSharp;

namespace CodeSoupCafe.Maui.Tests.Graphics.Vector;

public class VectorSourceTests
{
  private const string Shapes =
    "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 100 100\">" +
    "<rect id=\"a\" x=\"10\" y=\"10\" width=\"20\" height=\"20\"/>" +
    "<circle id=\"b\" cx=\"70\" cy=\"70\" r=\"10\"/>" +
    "<g id=\"group\"><rect x=\"60\" y=\"10\" width=\"20\" height=\"20\"/></g>" +
    "</svg>";

  [Fact]
  public async Task Svg_HasTheViewBoxBoundsAndTheCacheHash()
  {
    var document = await SvgVectorSource.FromMarkup(Shapes).LoadAsync(CancellationToken.None);

    document.Bounds.Should().Be(new SKRect(0, 0, 100, 100));
    document.ContentHash.Should().Be(SvgPictureCache.GetOrParseEntry(Encoding.UTF8.GetBytes(Shapes)).ContentHash);
    document.HitTester.Should().NotBeNull();
  }

  [Fact]
  public async Task Svg_HitTestFindsTheElementOrNothing()
  {
    var hitTester = (await SvgVectorSource.FromMarkup(Shapes).LoadAsync(CancellationToken.None)).HitTester!;

    hitTester.FindElementAt(new SKPoint(15, 15)).Should().Be("a");
    hitTester.FindElementAt(new SKPoint(70, 70)).Should().Be("b");
    hitTester.FindElementAt(new SKPoint(45, 50)).Should().BeNull();
  }

  [Fact]
  public async Task Svg_HitTestOnAnElementWithNoIdReturnsTheParentId()
  {
    var hitTester = (await SvgVectorSource.FromMarkup(Shapes).LoadAsync(CancellationToken.None)).HitTester!;

    hitTester.FindElementAt(new SKPoint(70, 20)).Should().Be("group");
  }

  [Fact]
  public async Task Svg_ElementBoundsAreInPictureSpace()
  {
    var hitTester = (await SvgVectorSource.FromMarkup(Shapes).LoadAsync(CancellationToken.None)).HitTester!;

    hitTester.TryGetElementBounds("b", out var bounds).Should().BeTrue();
    bounds.Should().Be(new SKRect(60, 60, 80, 80));
    hitTester.TryGetElementBounds("missing", out _).Should().BeFalse();
  }

  [Fact]
  public async Task Picture_HasNoHitTesterAndAStableHash()
  {
    var picture = RecordSquare(SKColors.Blue);

    var first = await new PictureVectorSource(picture).LoadAsync(CancellationToken.None);
    var second = await new PictureVectorSource(picture).LoadAsync(CancellationToken.None);

    first.HitTester.Should().BeNull();
    first.Bounds.Should().Be(new SKRect(0, 0, 40, 40));
    second.ContentHash.Should().Be(first.ContentHash);
  }

  [Fact]
  public async Task Drawable_IsRecordedWithItsBoundsAndItsPixels()
  {
    var document = await new DrawableVectorSource(new RedSquareDrawable(), new RectF(0, 0, 50, 30)).LoadAsync(CancellationToken.None);

    document.Bounds.Should().Be(new SKRect(0, 0, 50, 30));
    using var bitmap = new SKBitmap(50, 30);
    using (var canvas = new SKCanvas(bitmap))
    {
      canvas.Clear(SKColors.Transparent);
      canvas.DrawPicture(document.Picture);
    }

    bitmap.GetPixel(25, 15).Should().Be(SKColors.Red);
  }

  [Fact]
  public void Resolver_DefaultFormsAcceptMarkupIconsAndPackageFiles()
  {
    var resolver = VectorSourceResolver.CreateDefault();

    resolver.Resolve(Shapes).Should().BeOfType<SvgVectorSource>();
    resolver.Resolve(CscIcons.Pin).Should().BeOfType<SvgVectorSource>();
    resolver.Resolve("floor_plan.svg").Should().BeOfType<SvgVectorSource>();
  }

  [Fact]
  public async Task Resolver_LoadsALibraryIcon()
  {
    var document = await VectorSourceResolver.CreateDefault().Resolve(CscIcons.Pin).LoadAsync(CancellationToken.None);

    document.Bounds.Width.Should().BeGreaterThan(0);
  }

  [Fact]
  public async Task Resolver_AppPackageFormReadsThroughTheOpener()
  {
    var opened = new List<string>();
    var form = new AppPackageSvgSourceForm(path =>
    {
      opened.Add(path);
      return Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(Shapes)));
    });

    var document = await new VectorSourceResolver([form]).Resolve("plans/floor.svg").LoadAsync(CancellationToken.None);

    opened.Should().Equal("plans/floor.svg");
    document.Bounds.Should().Be(new SKRect(0, 0, 100, 100));
  }

  [Fact]
  public void Resolver_RejectsAWebUrlByDefault()
  {
    var resolve = () => VectorSourceResolver.CreateDefault().Resolve("https://example.com/plan.svg");

    resolve.Should().Throw<NotSupportedException>();
  }

  [Fact]
  public void Resolver_AcceptsAWebUrlWhenTheAppAddsTheForm()
  {
    using var httpClient = new HttpClient();
    var resolver = new VectorSourceResolver([new InlineSvgSourceForm(), new WebSvgSourceForm(httpClient)]);

    resolver.Resolve("https://example.com/plan.svg").Should().BeOfType<SvgVectorSource>();
  }

  private static SKPicture RecordSquare(SKColor color)
  {
    using var recorder = new SKPictureRecorder();
    var canvas = recorder.BeginRecording(new SKRect(0, 0, 40, 40));
    using var paint = new SKPaint { Color = color };
    canvas.DrawRect(new SKRect(5, 5, 35, 35), paint);
    return recorder.EndRecording();
  }

  private sealed class RedSquareDrawable : IDrawable
  {
    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
      canvas.FillColor = Colors.Red;
      canvas.FillRectangle(dirtyRect);
    }
  }
}
