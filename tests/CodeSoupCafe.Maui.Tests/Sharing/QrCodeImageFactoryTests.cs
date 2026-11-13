using CodeSoupCafe.Maui.Sharing;
using SkiaSharp;

namespace CodeSoupCafe.Maui.Tests.Sharing;

public class QrCodeImageFactoryTests
{
  private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

  private static QrCodeImageFactory NewFactory() => new(new QrCodeBrand(new SKColor(0x1E, 0x33, 0x50), IconFileName: null));

  [Fact]
  public async Task Render_SmallPayload_ReturnsPng()
  {
    var png = await NewFactory().TryRenderPngAsync(new byte[300], CancellationToken.None);

    png.Should().NotBeNull();
    png![..PngSignature.Length].Should().Equal(PngSignature);
  }

  [Fact]
  public async Task Render_PayloadAtLimit_ReturnsPng()
  {
    var png = await NewFactory().TryRenderPngAsync(new byte[ShareConstants.MaxQrPayloadBytes], CancellationToken.None);

    png.Should().NotBeNull();
  }

  [Fact]
  public async Task Render_PayloadOverLimit_ReturnsNull()
  {
    var png = await NewFactory().TryRenderPngAsync(new byte[ShareConstants.MaxQrPayloadBytes + 1], CancellationToken.None);

    png.Should().BeNull();
  }
}
