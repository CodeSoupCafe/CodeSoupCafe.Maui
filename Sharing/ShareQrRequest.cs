namespace CodeSoupCafe.Maui.Sharing;

/// <summary>What the share popup shows and shares. The app supplies each file button, so it picks the formats and any unlock check.</summary>
/// <param name="QrFileName">Cache file name for the QR PNG, such as "chart-1234-qr.png".</param>
/// <param name="FileActions">One button each, under "Share QR code". The popup closes before the chosen action runs.</param>
public sealed record ShareQrRequest(
  string Title,
  string Subtitle,
  byte[] Payload,
  string QrFileName,
  IReadOnlyList<ShareFileAction> FileActions);

/// <summary>A share button in the popup. ShareAsync runs after the popup closes, so its dialogs and the share sheet show on top.</summary>
public sealed record ShareFileAction(string Text, Func<CancellationToken, Task> ShareAsync);
