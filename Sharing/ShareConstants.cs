namespace CodeSoupCafe.Maui.Sharing;

/// <summary>Wire-format constants for the signed share payload (spec 007).</summary>
public static class ShareConstants
{
  public const int OffsetFormatVersion = 0;
  public const int OffsetSignatureBlob = 1;

  /// <summary>P-256 X and Y, 32 bytes each.</summary>
  public const int SignerPublicKeyBytes = 64;

  /// <summary>ECDSA P-256 in IEEE P1363 fixed-field form.</summary>
  public const int SignatureBytes = 64;

  /// <summary>The signer's public key, then the signature.</summary>
  public const int SignatureBlobBytes = SignerPublicKeyBytes + SignatureBytes;

  public const int HeaderBytes = OffsetSignatureBlob + SignatureBlobBytes;

  /// <summary>QR v40 in binary mode at ECC level L. The factory uses the strongest level that fits (H 1273, Q 1663, M 2331, L 2953 bytes).</summary>
  public const int MaxQrPayloadBytes = 2953;

  /// <summary>Largest body a decode accepts, so a small compression bomb cannot use all memory.</summary>
  public const int MaxDecompressedBodyBytes = 1024 * 1024;

  /// <summary>Share link query parameter that holds the base64url payload.</summary>
  public const string UriDataParameter = "d";

  public const string QrPngMimeType = "image/png";
}
