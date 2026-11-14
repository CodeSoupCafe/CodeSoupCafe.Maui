namespace CodeSoupCafe.Maui.Sharing;

using CodeSoupCafe.Maui.Infrastructure.Resources;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

/// <summary>Drives the share popup: the QR code, "Share QR code" and "Share as file".</summary>
public sealed class ShareQrViewModel : ReactiveObject, IDisposable
{
  private readonly ShareQrRequest request;
  private readonly MultipleDisposable disposables = new();

  private ShareQrViewModel(ShareQrRequest request, byte[]? qrCodePng, ILogger<ShareQrViewModel>? logger)
  {
    this.request = request;
    QrCodePng = qrCodePng;

    ShareQrCommand = ReactiveCommand.CreateFromTask(ShareQrAsync, this.WhenAnyValue(viewModel => viewModel.HasQrCode));
    ShareFileCommand = ReactiveCommand.CreateFromTask(ShareFileAsync);
    CloseCommand = ReactiveCommand.Create(() => RxVoid.Default);

    disposables.Add(ShareQrCommand);
    disposables.Add(ShareFileCommand);
    disposables.Add(CloseCommand);
    disposables.Add(ShareQrCommand.ThrownExceptions
      .Merge(ShareFileCommand.ThrownExceptions)
      .Subscribe(exception => logger?.LogError(exception, "Share failed for {Title}", request.Title)));
  }

  public string Title => request.Title;

  public string Subtitle => request.Subtitle;

  /// <summary>PNG bytes of the QR code, or null when the payload is too large for one.</summary>
  public byte[]? QrCodePng { get; }

  public bool HasQrCode => QrCodePng is not null;

  public bool IsTooLargeForQr => QrCodePng is null;

  public string ShareQrText => GlobalStrings.ShareQrCode;

  public string ShareFileText => GlobalStrings.ShareAsFile;

  public string TooLargeText => GlobalStrings.ShareTooLargeForQr;

  public string QrCodeImageDescription => GlobalStrings.QrCodeImageDescription;

  public ReactiveCommand<RxVoid, RxVoid> ShareQrCommand { get; }

  public ReactiveCommand<RxVoid, RxVoid> ShareFileCommand { get; }

  public ReactiveCommand<RxVoid, RxVoid> CloseCommand { get; }

  /// <summary>Draws the QR off the UI thread, then makes the view model on the UI thread (Android Looper requirement).</summary>
  public static async Task<ShareQrViewModel> CreateAsync(
    ShareQrRequest request,
    IQrCodeImageFactory qrCodeImageFactory,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(request);
    ArgumentNullException.ThrowIfNull(qrCodeImageFactory);

    var qrCodePng = await qrCodeImageFactory.TryRenderPngAsync(request.Payload, cancellationToken).ConfigureAwait(false);
    var logger = IPlatformApplication.Current?.Services?.GetService<ILogger<ShareQrViewModel>>();

    return await MainThread.InvokeOnMainThreadAsync(() => new ShareQrViewModel(request, qrCodePng, logger));
  }

  public void Dispose() => disposables.Dispose();

  private async Task ShareQrAsync(CancellationToken cancellationToken)
  {
    if (QrCodePng is null)
      return;

    var filePath = Path.Combine(FileSystem.CacheDirectory, Path.GetFileName(request.QrFileName));
    await File.WriteAllBytesAsync(filePath, QrCodePng, cancellationToken);

    await Share.Default.RequestAsync(new ShareFileRequest
    {
      Title = request.Title,
      File = new ShareFile(filePath, ShareConstants.QrPngMimeType)
    });
  }

  private async Task ShareFileAsync(CancellationToken cancellationToken)
  {
    var file = await request.CreateShareFileAsync(cancellationToken);

    await Share.Default.RequestAsync(new ShareFileRequest
    {
      Title = request.Title,
      File = file
    });
  }
}
