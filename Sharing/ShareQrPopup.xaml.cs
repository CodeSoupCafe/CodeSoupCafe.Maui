namespace CodeSoupCafe.Maui.Sharing;

using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;
using ReactiveUI.Primitives;

/// <summary>The share popup. Show it with <see cref="ShowAsync"/>; it closes on the close button, a file button, or a tap outside.</summary>
public partial class ShareQrPopup : Popup
{
  // The QR image fills the popup width, up to the popup's own limit, and leaves room for the title and the buttons.
  private const double MaxQrImageSide = 460;
  private const double MinQrImageSide = 220;
  private const double QrImageHorizontalInset = 80;
  private const double QrImageVerticalInset = 420;

  private readonly IDisposable closeSubscription;

  public ShareQrPopup(ShareQrViewModel viewModel)
  {
    ArgumentNullException.ThrowIfNull(viewModel);

    InitializeComponent();
    BindingContext = viewModel;

    if (viewModel.QrCodePng is { } qrCodePng)
    {
      QrCodeImage.Source = ImageSource.FromStream(() => new MemoryStream(qrCodePng));
      QrCodeImage.WidthRequest = QrCodeImage.HeightRequest = QrImageSide();
    }

    closeSubscription = viewModel.CloseRequested.Subscribe(closed => _ = CloseAsync());
  }

  /// <summary>Builds the QR, shows the popup on the page, and waits until it closes. Then it runs the file action that the user chose.</summary>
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

    if (viewModel.ChosenAction is { } chosenAction)
      await MainThread.InvokeOnMainThreadAsync(() => chosenAction.ShareAsync(cancellationToken));
  }

  private static double QrImageSide()
  {
    var display = DeviceDisplay.Current.MainDisplayInfo;
    var density = display.Density > 0 ? display.Density : 1;
    var width = (display.Width / density) - QrImageHorizontalInset;
    var height = (display.Height / density) - QrImageVerticalInset;
    return Math.Clamp(Math.Min(width, height), MinQrImageSide, MaxQrImageSide);
  }
}
