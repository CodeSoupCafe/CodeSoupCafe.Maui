namespace CodeSoupCafe.Maui.Sharing;

using CodeSoupCafe.Maui.Infrastructure.Resources;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

/// <summary>A file button in the share popup.</summary>
public sealed record ShareFileActionItem(string Text, ReactiveCommand<RxVoid, RxVoid> Command);

/// <summary>Drives the share popup: the QR code, "Share QR code" and the app's file buttons.</summary>
public sealed class ShareQrViewModel : ReactiveObject, IDisposable
{
  private readonly ShareQrRequest request;
  private readonly MultipleDisposable disposables = new();

  private ShareQrViewModel(ShareQrRequest request, byte[]? qrCodePng, ILogger<ShareQrViewModel>? logger)
  {
    this.request = request;
    QrCodePng = qrCodePng;

    ShareQrCommand = ReactiveCommand.CreateFromTask(ShareQrAsync, this.WhenAnyValue(viewModel => viewModel.HasQrCode));
    CloseCommand = ReactiveCommand.Create(() => RxVoid.Default);
    FileActionItems = request.FileActions
      .Select(action => new ShareFileActionItem(action.Text, ReactiveCommand.Create(() => Choose(action))))
      .ToList();

    disposables.Add(ShareQrCommand);
    disposables.Add(CloseCommand);
    foreach (var item in FileActionItems)
      disposables.Add(item.Command);
    disposables.Add(ShareQrCommand.ThrownExceptions
      .Subscribe(exception => logger?.LogError(exception, "Share failed for {Title}", request.Title)));

    CloseRequested = FileActionItems.Select(item => (IObservable<RxVoid>)item.Command).Prepend(CloseCommand).Merge();
  }

  public string Title => request.Title;

  public string Subtitle => request.Subtitle;

  /// <summary>PNG bytes of the QR code, or null when the payload is too large for one.</summary>
  public byte[]? QrCodePng { get; }

  public bool HasQrCode => QrCodePng is not null;

  public bool IsTooLargeForQr => QrCodePng is null;

  public string ShareQrText => GlobalStrings.ShareQrCode;

  public string TooLargeText => GlobalStrings.ShareTooLargeForQr;

  public string QrCodeImageDescription => GlobalStrings.QrCodeImageDescription;

  public ReactiveCommand<RxVoid, RxVoid> ShareQrCommand { get; }

  public ReactiveCommand<RxVoid, RxVoid> CloseCommand { get; }

  public IReadOnlyList<ShareFileActionItem> FileActionItems { get; }

  /// <summary>The close button or a file button.</summary>
  public IObservable<RxVoid> CloseRequested { get; }

  /// <summary>The file button the user tapped. ShareQrPopup.ShowAsync runs it after the popup closes.</summary>
  public ShareFileAction? ChosenAction { get; private set; }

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

  // The first tap wins; a second tap before the popup closes changes nothing.
  private RxVoid Choose(ShareFileAction action)
  {
    ChosenAction ??= action;
    return RxVoid.Default;
  }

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
}
