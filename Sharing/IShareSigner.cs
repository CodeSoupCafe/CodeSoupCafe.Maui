namespace CodeSoupCafe.Maui.Sharing;

/// <summary>Signs share content with this device's key and verifies content from any device.</summary>
public interface IShareSigner
{
  /// <summary>Returns the signature blob: the 64-byte signer public key, then the 64-byte signature.</summary>
  Task<byte[]> SignAsync(byte[] content, CancellationToken cancellationToken);

  ShareTrustStatus Verify(ReadOnlySpan<byte> signatureBlob, ReadOnlySpan<byte> content);

  /// <summary>A short, readable fingerprint of this device's public key.</summary>
  Task<string> GetPublicKeyFingerprintAsync(CancellationToken cancellationToken);
}
