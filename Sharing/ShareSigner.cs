namespace CodeSoupCafe.Maui.Sharing;

using System.Buffers.Text;
using System.Security.Cryptography;
using Microsoft.Maui.Storage;

/// <summary>One ECDSA P-256 key per device in SecureStorage. The public key travels with the signature. Register it as a singleton.</summary>
public sealed class ShareSigner : IShareSigner
{
  private const int CoordinateBytes = 32;
  private const int FingerprintBytes = 16;
  private const int FingerprintGroupLength = 4;
  private const char FingerprintSeparator = '-';

  private readonly ISecureStorage secureStorage;
  private readonly string storageKey;
  private readonly IReadOnlyList<byte[]> trustedPublicKeys;
  private readonly SemaphoreSlim signingKeyLock = new(1, 1);
  private byte[]? signingKeyPkcs8;

  /// <param name="storageKey">The SecureStorage key that holds this app's private key.</param>
  /// <param name="trustedPublicKeys">Raw 64-byte X‖Y keys whose signatures show as Trusted, such as a team key.</param>
  public ShareSigner(ISecureStorage secureStorage, string storageKey, IReadOnlyList<byte[]>? trustedPublicKeys = null)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(storageKey);
    this.secureStorage = secureStorage ?? throw new ArgumentNullException(nameof(secureStorage));
    this.storageKey = storageKey;
    this.trustedPublicKeys = [.. (trustedPublicKeys ?? []).Select(ValidatedTrustedKey)];
  }

  private static byte[] ValidatedTrustedKey(byte[] publicKey) =>
    publicKey?.Length == ShareConstants.SignerPublicKeyBytes
      ? [.. publicKey]
      : throw new ArgumentException($"A trusted public key must be {ShareConstants.SignerPublicKeyBytes} raw X‖Y bytes.", nameof(publicKey));

  public async Task<byte[]> SignAsync(byte[] content, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(content);

    using var signingKey = await GetOrCreateSigningKeyAsync(cancellationToken).ConfigureAwait(false);
    var signature = signingKey.SignData(content, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

    var blob = new byte[ShareConstants.SignatureBlobBytes];
    RawPublicKey(signingKey).CopyTo(blob, 0);
    signature.CopyTo(blob.AsSpan(ShareConstants.SignerPublicKeyBytes));
    return blob;
  }

  public ShareTrustStatus Verify(ReadOnlySpan<byte> signatureBlob, ReadOnlySpan<byte> content)
  {
    if (signatureBlob.Length != ShareConstants.SignatureBlobBytes)
      return ShareTrustStatus.Tampered;

    var signerPublicKey = signatureBlob[..ShareConstants.SignerPublicKeyBytes];

    try
    {
      using var signerKey = ImportRawPublicKey(signerPublicKey);
      if (!signerKey.VerifyData(
            content,
            signatureBlob[ShareConstants.SignerPublicKeyBytes..],
            HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
        return ShareTrustStatus.Tampered;
    }
    catch (CryptographicException)
    {
      return ShareTrustStatus.Tampered;
    }

    foreach (var trustedPublicKey in trustedPublicKeys)
    {
      if (signerPublicKey.SequenceEqual(trustedPublicKey))
        return ShareTrustStatus.Trusted;
    }

    return ShareTrustStatus.Signed;
  }

  public async Task<string> GetPublicKeyFingerprintAsync(CancellationToken cancellationToken)
  {
    using var signingKey = await GetOrCreateSigningKeyAsync(cancellationToken).ConfigureAwait(false);
    return Fingerprint(RawPublicKey(signingKey));
  }

  /// <summary>Gets this device's key from SecureStorage, or makes and stores one the first time. A new key is used only once it is stored.</summary>
  private async Task<ECDsa> GetOrCreateSigningKeyAsync(CancellationToken cancellationToken)
  {
    byte[] pkcs8;
    await signingKeyLock.WaitAsync(cancellationToken).ConfigureAwait(false);
    try
    {
      if (signingKeyPkcs8 is null)
      {
        var stored = await secureStorage.GetAsync(storageKey).ConfigureAwait(false);
        if (stored is not null)
        {
          signingKeyPkcs8 = Base64Url.DecodeFromChars(stored);
        }
        else
        {
          using var created = ECDsa.Create(ECCurve.NamedCurves.nistP256);
          var createdPkcs8 = created.ExportPkcs8PrivateKey();
          await secureStorage.SetAsync(storageKey, Base64Url.EncodeToString(createdPkcs8)).ConfigureAwait(false);
          signingKeyPkcs8 = createdPkcs8;
        }
      }

      pkcs8 = signingKeyPkcs8;
    }
    finally
    {
      signingKeyLock.Release();
    }

    var signingKey = ECDsa.Create();
    try
    {
      signingKey.ImportPkcs8PrivateKey(pkcs8, out _);
      return signingKey;
    }
    catch
    {
      signingKey.Dispose();
      throw;
    }
  }

  private static byte[] RawPublicKey(ECDsa key)
  {
    var point = key.ExportParameters(includePrivateParameters: false).Q;
    return [.. point.X!, .. point.Y!];
  }

  // Windows CNG reports a point that is not on the curve as PlatformNotSupportedException; callers expect CryptographicException.
  private static ECDsa ImportRawPublicKey(ReadOnlySpan<byte> rawPublicKey)
  {
    try
    {
      return ECDsa.Create(new ECParameters
      {
        Curve = ECCurve.NamedCurves.nistP256,
        Q = new ECPoint
        {
          X = rawPublicKey[..CoordinateBytes].ToArray(),
          Y = rawPublicKey[CoordinateBytes..].ToArray()
        }
      });
    }
    catch (PlatformNotSupportedException exception)
    {
      throw new CryptographicException(exception.Message, exception);
    }
  }

  private static string Fingerprint(ReadOnlySpan<byte> rawPublicKey) =>
    string.Join(
      FingerprintSeparator,
      Convert.ToHexString(SHA256.HashData(rawPublicKey)[..FingerprintBytes])
        .Chunk(FingerprintGroupLength)
        .Select(group => new string(group)));
}
