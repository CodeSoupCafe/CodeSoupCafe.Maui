namespace CodeSoupCafe.Maui.Sharing;

using BarcodeScanning;
using CodeSoupCafe.Maui.Infrastructure.Resources;
using Microsoft.Extensions.Logging;

/// <summary>Modal camera page for QR codes. The app calls UseBarcodeScanning() and declares the camera permission.</summary>
public partial class QrScannerPage : ContentPage
{
  private readonly QrScannerViewModel viewModel;
  private readonly ILogger<QrScannerPage>? logger;

  public QrScannerPage(QrScannerViewModel viewModel, ILogger<QrScannerPage>? logger = null)
  {
    this.viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
    this.logger = logger;
    InitializeComponent();
    BindingContext = viewModel;
  }

  /// <summary>Opens the scanner and returns true when the handler took a code. The handler closes its own UI before it returns.</summary>
  public static async Task<bool> ScanAsync(
    INavigation navigation,
    Func<ScannedQrCode, Task<bool>> handleCode,
    string? instruction = null)
  {
    ArgumentNullException.ThrowIfNull(navigation);

    var services = IPlatformApplication.Current?.Services;
    using var viewModel = new QrScannerViewModel(handleCode, instruction, services?.GetService<ILogger<QrScannerViewModel>>());
    var page = new QrScannerPage(viewModel, services?.GetService<ILogger<QrScannerPage>>());

    await MainThread.InvokeOnMainThreadAsync(() => navigation.PushModalAsync(page));
    var accepted = await viewModel.Completion;

    await MainThread.InvokeOnMainThreadAsync(async () =>
    {
      if (!navigation.ModalStack.Contains(page))
        return;
      if (navigation.ModalStack[^1] != page)
        throw new InvalidOperationException("The QR code handler left a modal page on top of the QR scanner.");

      await navigation.PopModalAsync();
    });

    return accepted;
  }

  protected override async void OnAppearing()
  {
    base.OnAppearing();

    try
    {
      if (await Methods.AskForRequiredPermissionAsync())
      {
        viewModel.Resume();
        return;
      }

      logger?.LogWarning("Camera permission was denied");
      if (await DisplayAlertAsync(GlobalStrings.CameraPermissionTitle, GlobalStrings.CameraPermissionMessage, GlobalStrings.OpenSettings, GlobalStrings.Cancel))
        AppInfo.Current.ShowSettingsUI();
    }
    catch (Exception exception)
    {
      logger?.LogError(exception, "Camera permission request failed");
    }

    viewModel.Cancel();
  }

  protected override void OnDisappearing()
  {
    base.OnDisappearing();
    viewModel.Pause();

    // Something else closed the page, so end the scan instead of leaving ScanAsync waiting.
    if (!Navigation.ModalStack.Contains(this))
      viewModel.Cancel();
  }

  protected override bool OnBackButtonPressed()
  {
    viewModel.Cancel();
    return true;
  }
}
