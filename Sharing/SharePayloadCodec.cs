namespace CodeSoupCafe.Maui.Sharing;

using System.Buffers.Text;
using System.IO.Compression;
using System.Web;

/// <summary>Body bytes from a share payload, and what its signature proves.</summary>
public sealed record SharedContent(byte[] Body, ShareTrustStatus TrustStatus);

/// <summary>Signed share payload: [format version][signer key][signature][Brotli body]. The signature covers the version and the plain body.</summary>
public sealed class SharePayloadCodec
{
  private const int DecompressBufferBytes = 16 * 1024;

  private readonly IShareSigner signer;
  private readonly byte formatVersion;

  /// <param name="formatVersion">The app's own wire format version. A reader rejects every other value.</param>
  public SharePayloadCodec(IShareSigner signer, byte formatVersion)
  {
    this.signer = signer ?? throw new ArgumentNullException(nameof(signer));
    this.formatVersion = formatVersion;
  }

  public async Task<byte[]> EncodeAsync(byte[] body, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(body);

    var signatureBlob = await signer.SignAsync(SignedContent(body), cancellationToken).ConfigureAwait(false);
    var compressed = Compress(body);

    var payload = new byte[ShareConstants.HeaderBytes + compressed.Length];
    payload[ShareConstants.OffsetFormatVersion] = formatVersion;
    signatureBlob.CopyTo(payload.AsSpan(ShareConstants.OffsetSignatureBlob));
    compressed.CopyTo(payload.AsSpan(ShareConstants.HeaderBytes));
    return payload;
  }

  /// <summary>Null when the payload is short, has another format version, or does not decompress. A bad signature returns Tampered, not null.</summary>
  public SharedContent? TryDecode(ReadOnlySpan<byte> payload)
  {
    if (payload.Length <= ShareConstants.HeaderBytes)
      return null;
    if (payload[ShareConstants.OffsetFormatVersion] != formatVersion)
      return null;

    var body = TryDecompress(payload[ShareConstants.HeaderBytes..]);
    if (body is null)
      return null;

    var signatureBlob = payload.Slice(ShareConstants.OffsetSignatureBlob, ShareConstants.SignatureBlobBytes);
    return new SharedContent(body, signer.Verify(signatureBlob, SignedContent(body)));
  }

  /// <summary>The share link for a payload: scheme://host?d=base64url.</summary>
  public static string BuildShareUri(string scheme, string host, ReadOnlySpan<byte> payload) =>
    $"{scheme}://{host}?{ShareConstants.UriDataParameter}={Base64Url.EncodeToString(payload)}";

  /// <summary>The payload bytes in a share link, or null when the link is not this scheme and host or does not parse.</summary>
  public static byte[]? TryReadShareUri(string? uri, string scheme, string host)
  {
    if (string.IsNullOrEmpty(uri) || !Uri.TryCreate(uri, UriKind.Absolute, out var parsedUri))
      return null;
    if (!string.Equals(parsedUri.Scheme, scheme, StringComparison.OrdinalIgnoreCase)
        || !string.Equals(parsedUri.Host, host, StringComparison.OrdinalIgnoreCase))
      return null;

    var data = HttpUtility.ParseQueryString(parsedUri.Query)[ShareConstants.UriDataParameter];
    if (string.IsNullOrEmpty(data))
      return null;

    try
    {
      return Base64Url.DecodeFromChars(data);
    }
    catch (FormatException)
    {
      return null;
    }
  }

  private byte[] SignedContent(byte[] body)
  {
    var content = new byte[1 + body.Length];
    content[0] = formatVersion;
    body.CopyTo(content, 1);
    return content;
  }

  private static byte[] Compress(byte[] input)
  {
    using var output = new MemoryStream();
    using (var brotli = new BrotliStream(output, CompressionLevel.SmallestSize, leaveOpen: true))
      brotli.Write(input, 0, input.Length);
    return output.ToArray();
  }

  private static byte[]? TryDecompress(ReadOnlySpan<byte> input)
  {
    try
    {
      using var source = new MemoryStream(input.ToArray());
      using var brotli = new BrotliStream(source, CompressionMode.Decompress);
      using var output = new MemoryStream();
      var buffer = new byte[DecompressBufferBytes];
      int bytesRead;
      while ((bytesRead = brotli.Read(buffer, 0, buffer.Length)) > 0)
      {
        if (output.Length + bytesRead > ShareConstants.MaxDecompressedBodyBytes)
          return null;
        output.Write(buffer, 0, bytesRead);
      }

      return output.ToArray();
    }
    catch (InvalidDataException)
    {
      return null;
    }
    catch (InvalidOperationException)
    {
      // BrotliStream throws this, not InvalidDataException, when the compressed body is corrupt.
      return null;
    }
  }
}
