namespace CodeSoupCafe.Maui.Sharing;

using Microsoft.Maui.ApplicationModel.DataTransfer;

/// <summary>What the share popup shows and shares. The app makes the file for "Share as file", so it picks the format and extension.</summary>
/// <param name="QrFileName">Cache file name for the QR PNG, such as "chart-1234-qr.png".</param>
public sealed record ShareQrRequest(
  string Title,
  string Subtitle,
  byte[] Payload,
  string QrFileName,
  Func<CancellationToken, Task<ShareFile>> CreateShareFileAsync);
