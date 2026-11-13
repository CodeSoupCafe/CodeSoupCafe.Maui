namespace CodeSoupCafe.Maui.Sharing;

/// <summary>Draws a share payload as a branded QR code PNG.</summary>
public interface IQrCodeImageFactory
{
  /// <summary>PNG bytes, or null when the payload is larger than <see cref="ShareConstants.MaxQrPayloadBytes"/>.</summary>
  Task<byte[]?> TryRenderPngAsync(byte[] payload, CancellationToken cancellationToken);
}
