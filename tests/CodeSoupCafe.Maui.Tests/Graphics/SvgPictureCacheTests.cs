using System.Text;
using CodeSoupCafe.Maui.Graphics;
using SkiaSharp;

namespace CodeSoupCafe.Maui.Tests.Graphics;

public class SvgPictureCacheTests
{
  private const string Square = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\"><rect x=\"2\" y=\"2\" width=\"20\" height=\"20\" fill=\"#000\"/></svg>";
  private const string Circle = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\"><circle cx=\"12\" cy=\"12\" r=\"10\" fill=\"#000\"/></svg>";

  [Fact]
  public void SameBytes_ReturnTheSamePicture()
  {
    var first = SvgPictureCache.GetOrParse(Encoding.UTF8.GetBytes(Square));
    var second = SvgPictureCache.GetOrParse(Encoding.UTF8.GetBytes(Square));

    first.Should().NotBeNull();
    second.Should().BeSameAs(first, "the key is the content hash, so equal bytes parse once");
  }

  [Fact]
  public void DifferentBytes_ReturnDifferentPictures()
  {
    var square = SvgPictureCache.GetOrParse(Encoding.UTF8.GetBytes(Square));
    var circle = SvgPictureCache.GetOrParse(Encoding.UTF8.GetBytes(Circle));

    circle.Should().NotBeSameAs(square);
  }

  [Fact]
  public void Picture_HasTheViewBoxBounds()
  {
    var picture = SvgPictureCache.GetOrParse(Encoding.UTF8.GetBytes(Square));

    picture!.CullRect.Should().Be(new SKRect(0, 0, 24, 24));
  }
}
