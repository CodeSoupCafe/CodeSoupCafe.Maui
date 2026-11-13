namespace CodeSoupCafe.Maui.Sharing;

using BarcodeScanning;
using CodeSoupCafe.Maui.Infrastructure.Resources;
using Microsoft.Extensions.Logging;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.SourceGenerators;

/// <summary>One scanned QR code. A binary share payload is in RawBytes.</summary>
public sealed record ScannedQrCode(byte[] RawBytes, string RawValue);

/// <summary>Sends each new QR code to the app handler with the camera paused. True closes the page; false resumes the camera.</summary>
public sealed partial class QrScannerViewModel : ReactiveObject, IDisposable
{
  private readonly Func<ScannedQrCode, Task<bool>> handleCode;
  private readonly TaskCompletionSource<bool> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
  private readonly IDisposable errorSubscription;
  private bool isHandling;
  private bool isCancelRequested;
  private ScannedQrCode? lastRejectedCode;

  [Reactive]
  private bool isCameraEnabled;

  public QrScannerViewModel(Func<ScannedQrCode, Task<bool>> handleCode, string? instruction = null, ILogger<QrScannerViewModel>? logger = null)
  {
    this.handleCode = handleCode ?? throw new ArgumentNullException(nameof(handleCode));
    Instruction = instruction ?? GlobalStrings.QrScannerInstruction;
    CancelCommand = ReactiveCommand.Create(Cancel);

    errorSubscription = DetectionFinishedCommand.ThrownExceptions.Subscribe(exception =>
    {
      logger?.LogError(exception, "QR code handler failed");
      Resume();
    });
  }

  public string Instruction { get; }

  public ReactiveCommand<RxVoid, RxVoid> CancelCommand { get; }

  /// <summary>True when the handler took a code, false when the user closed the page.</summary>
  public Task<bool> Completion => completion.Task;

  /// <summary>Turns the camera on, unless a code is being handled or the scan is over.</summary>
  public void Resume()
  {
    if (!isHandling && !completion.Task.IsCompleted)
      IsCameraEnabled = true;
  }

  public void Pause() => IsCameraEnabled = false;

  /// <summary>Ends the scan with false. While the handler runs, the scan ends after it, unless the handler took the code.</summary>
  public void Cancel()
  {
    IsCameraEnabled = false;
    if (isHandling)
      isCancelRequested = true;
    else
      completion.TrySetResult(false);
  }

  public void Dispose()
  {
    errorSubscription.Dispose();
    CancelCommand.Dispose();
    DetectionFinishedCommand.Dispose();
  }

  [ReactiveCommand]
  private async Task DetectionFinished(IReadOnlySet<BarcodeResult> results)
  {
    if (isHandling || completion.Task.IsCompleted)
      return;

    // An empty frame clears the rejected code, so the user can show the same code again.
    if (results is null || results.Count == 0)
    {
      lastRejectedCode = null;
      return;
    }

    var codes = results
      .Select(result => new ScannedQrCode(result.RawBytes ?? [], result.RawValue ?? string.Empty))
      .Where(code => !IsLastRejected(code))
      .ToList();
    if (codes.Count == 0)
      return;

    isHandling = true;
    IsCameraEnabled = false;
    try
    {
      foreach (var code in codes)
      {
        if (await MainThread.InvokeOnMainThreadAsync(() => handleCode(code)))
        {
          completion.TrySetResult(true);
          return;
        }

        lastRejectedCode = code;
      }
    }
    finally
    {
      isHandling = false;
    }

    if (isCancelRequested)
      completion.TrySetResult(false);
    else
      Resume();
  }

  private bool IsLastRejected(ScannedQrCode code) =>
    lastRejectedCode is { } rejected
    && rejected.RawValue == code.RawValue
    && rejected.RawBytes.AsSpan().SequenceEqual(code.RawBytes);
}
