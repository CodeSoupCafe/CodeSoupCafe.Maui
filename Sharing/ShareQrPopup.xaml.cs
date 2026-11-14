namespace CodeSoupCafe.Maui.Sharing;

using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;
using ReactiveUI.Primitives;

/// <summary>The share popup. Show it with <see cref="ShowAsync"/>; it closes on the close button or a tap outside.</summary>
public partial class ShareQrPopup : Popup
{
  private readonly IDisposable closeSubscription;

  public ShareQrPopup(ShareQrViewModel viewModel)
  {
    ArgumentNullException.ThrowIfNull(viewModel);

    InitializeComponent();
    BindingContext = viewModel;

    if (viewModel.QrCodePng is { } qrCodePng)
      QrCodeImage.Source = ImageSource.FromStream(() => new MemoryStream(qrCodePng));

    closeSubscription = viewModel.CloseCommand.Subscribe(closed => _ = CloseAsync());
  }

  /// <summary>Builds the QR, shows the popup on the page, and waits until it closes.</summary>
  public static async Task ShowAsync(
    Page page,
    ShareQrRequest request,
    IQrCodeImageFactory qrCodeImageFactory,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(page);

    using var viewModel = await ShareQrViewModel.CreateAsync(request, qrCodeImageFactory, cancellationToken);
    await MainThread.InvokeOnMainThreadAsync(async () =>
    {
      var popup = new ShareQrPopup(viewModel);
      try
      {
        await page.ShowPopupAsync(popup, PopupOptions.Empty, cancellationToken);
      }
      finally
      {
        popup.closeSubscription.Dispose();
      }
    });
  }
}
