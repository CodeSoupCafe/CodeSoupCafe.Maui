namespace AgentUI.Sample.Library;

using System.Globalization;
using System.Text;
using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;
using CodeSoupCafe.Maui.Sharing;
using SkiaSharp;

/// <summary>The QR share kit: a branded QR image, the share popup with a signed payload, and the camera scanner that checks the signature.</summary>
public sealed class QrSharePage : ShowcasePage
{
  private const string SignerStorageKey = "agentui-sample-share-key";
  private const byte PayloadFormatVersion = 1;
  private const string QrFileName = "agentui-sample-qr.png";
  private const string TextFileName = "agentui-sample-share.txt";
  private const double QrSize = 220;

  private readonly Entry payload = new();
  private readonly Image qrImage = new() { WidthRequest = QrSize, HeightRequest = QrSize, HorizontalOptions = LayoutOptions.Start };
  private readonly Label scanResult = new();
  private readonly QrCodeImageFactory qrFactory = new(new QrCodeBrand(new SKColor(0x51, 0x2B, 0xD4), null));
  private readonly SharePayloadCodec codec = new(new ShareSigner(SecureStorage.Default, SignerStorageKey), PayloadFormatVersion);

  public QrSharePage()
    : base(SampleStrings.QrPageTitle)
  {
    payload.Text = SampleStrings.QrDefaultPayload;
    scanResult.Text = SampleStrings.ScanIdle;
    SetSections(
      Section(SampleStrings.QrImageTitle, SampleStrings.QrImageDescription, new VerticalStackLayout { Spacing = 8, Children = { payload, Action(SampleStrings.DrawQrButton, DrawQr), qrImage } }),
      Section(SampleStrings.SharePopupTitle, SampleStrings.SharePopupDescription, Action(SampleStrings.OpenShareButton, OpenShare)),
      Section(SampleStrings.ScannerTitle, SampleStrings.ScannerDescription, new VerticalStackLayout { Spacing = 8, Children = { Action(SampleStrings.ScanButton, Scan), scanResult } }));
  }

  private async void DrawQr()
  {
    var signed = await codec.EncodeAsync(Encoding.UTF8.GetBytes(payload.Text ?? string.Empty), CancellationToken.None);
    var png = await qrFactory.TryRenderPngAsync(signed, CancellationToken.None);
    qrImage.Source = png is null ? null : ImageSource.FromStream(() => new MemoryStream(png));
  }

  private async void OpenShare()
  {
    var text = payload.Text ?? string.Empty;
    var signed = await codec.EncodeAsync(Encoding.UTF8.GetBytes(text), CancellationToken.None);
    var shareText = new ShareFileAction(SampleStrings.ShareTextFileButton, async cancellationToken =>
    {
      var path = Path.Combine(FileSystem.CacheDirectory, TextFileName);
      await File.WriteAllTextAsync(path, text, cancellationToken);
      await Share.Default.RequestAsync(new ShareFileRequest(SampleStrings.SharePopupTitle, new ShareFile(path)));
    });
    var request = new ShareQrRequest(SampleStrings.SharePopupTitle, SampleStrings.SharePopupSubtitle, signed, QrFileName, [shareText]);
    await ShareQrPopup.ShowAsync(this, request, qrFactory, CancellationToken.None);
  }

  // A signed sample payload shows its text and trust; any other QR shows its raw value.
  private async void Scan()
  {
    await QrScannerPage.ScanAsync(Navigation, code =>
    {
      var content = codec.TryDecode(code.RawBytes);
      var text = content is null
        ? string.Format(CultureInfo.CurrentCulture, SampleStrings.ScanRawFormat, code.RawValue)
        : string.Format(CultureInfo.CurrentCulture, SampleStrings.ScanSignedFormat, Encoding.UTF8.GetString(content.Body), content.TrustStatus);
      MainThread.BeginInvokeOnMainThread(() => scanResult.Text = text);
      return Task.FromResult(true);
    }, SampleStrings.ScanInstruction);
  }
}
