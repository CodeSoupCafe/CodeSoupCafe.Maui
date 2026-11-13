using System.Text;
using CodeSoupCafe.Maui.Sharing;

namespace CodeSoupCafe.Maui.Tests.Sharing;

public class SharePayloadCodecTests
{
  private const byte FormatVersion = 1;
  private const string StorageKey = "test.share.signing";
  private static readonly byte[] Body = Encoding.UTF8.GetBytes("{\"chart\":\"adult\",\"zones\":[1,2,3]}");

  private static SharePayloadCodec NewCodec(out ShareSigner signer, IReadOnlyList<byte[]>? trustedPublicKeys = null)
  {
    signer = new ShareSigner(new InMemorySecureStorage(), StorageKey, trustedPublicKeys);
    return new SharePayloadCodec(signer, FormatVersion);
  }

  [Fact]
  public async Task Decode_EncodedBody_ReturnsSameBodyAndSigned()
  {
    var codec = NewCodec(out _);

    var payload = await codec.EncodeAsync(Body, CancellationToken.None);
    var content = codec.TryDecode(payload);

    content.Should().NotBeNull();
    content!.Body.Should().Equal(Body);
    content.TrustStatus.Should().Be(ShareTrustStatus.Signed);
  }

  [Fact]
  public async Task Decode_PayloadFromAnotherDevice_ReturnsSigned()
  {
    var sender = NewCodec(out _);
    var receiver = NewCodec(out _);

    var payload = await sender.EncodeAsync(Body, CancellationToken.None);

    receiver.TryDecode(payload)!.TrustStatus.Should().Be(ShareTrustStatus.Signed);
  }

  [Fact]
  public async Task Decode_ChangedSignatureByte_ReturnsTampered()
  {
    var codec = NewCodec(out _);
    var payload = await codec.EncodeAsync(Body, CancellationToken.None);

    payload[ShareConstants.OffsetSignatureBlob + ShareConstants.SignerPublicKeyBytes + 5] ^= 0xFF;

    codec.TryDecode(payload)!.TrustStatus.Should().Be(ShareTrustStatus.Tampered);
  }

  [Fact]
  public async Task Decode_BodyFromAnotherPayload_ReturnsTampered()
  {
    var codec = NewCodec(out _);
    var original = await codec.EncodeAsync(Body, CancellationToken.None);
    var other = await codec.EncodeAsync(Encoding.UTF8.GetBytes("{\"chart\":\"child\"}"), CancellationToken.None);

    var spliced = original[..ShareConstants.HeaderBytes].Concat(other[ShareConstants.HeaderBytes..]).ToArray();

    codec.TryDecode(spliced)!.TrustStatus.Should().Be(ShareTrustStatus.Tampered);
  }

  [Fact]
  public async Task Decode_OtherFormatVersion_ReturnsNull()
  {
    var codec = NewCodec(out var signer);
    var payload = await codec.EncodeAsync(Body, CancellationToken.None);

    new SharePayloadCodec(signer, FormatVersion + 1).TryDecode(payload).Should().BeNull();
  }

  [Fact]
  public void Decode_HeaderOnly_ReturnsNull()
  {
    var codec = NewCodec(out _);
    var payload = new byte[ShareConstants.HeaderBytes];
    payload[0] = FormatVersion;

    codec.TryDecode(payload).Should().BeNull();
  }

  [Fact]
  public void Decode_CorruptBody_ReturnsNull()
  {
    var codec = NewCodec(out _);
    var payload = new byte[ShareConstants.HeaderBytes + 16];
    payload[0] = FormatVersion;
    payload.AsSpan(ShareConstants.HeaderBytes).Fill(0xAB);

    codec.TryDecode(payload).Should().BeNull();
  }

  [Fact]
  public async Task Decode_SignedByTrustedKey_ReturnsTrusted()
  {
    var sender = NewCodec(out _);
    var payload = await sender.EncodeAsync(Body, CancellationToken.None);

    var receiver = NewCodec(out _, [SignerPublicKey(payload)]);

    receiver.TryDecode(payload)!.TrustStatus.Should().Be(ShareTrustStatus.Trusted);
  }

  [Fact]
  public async Task Encode_SameDevice_KeepsOneKey()
  {
    var storage = new InMemorySecureStorage();
    var first = new SharePayloadCodec(new ShareSigner(storage, StorageKey), FormatVersion);
    var second = new SharePayloadCodec(new ShareSigner(storage, StorageKey), FormatVersion);

    var firstKey = SignerPublicKey(await first.EncodeAsync(Body, CancellationToken.None));
    var secondKey = SignerPublicKey(await second.EncodeAsync(Body, CancellationToken.None));

    secondKey.Should().Equal(firstKey);
  }

  private static byte[] SignerPublicKey(byte[] payload) =>
    payload[ShareConstants.OffsetSignatureBlob..(ShareConstants.OffsetSignatureBlob + ShareConstants.SignerPublicKeyBytes)];

  [Fact]
  public async Task Decode_BodyOverDecompressLimit_ReturnsNull()
  {
    var codec = NewCodec(out _);
    var payload = await codec.EncodeAsync(new byte[ShareConstants.MaxDecompressedBodyBytes + 1], CancellationToken.None);

    codec.TryDecode(payload).Should().BeNull();
  }

  [Fact]
  public async Task Decode_BodyAtDecompressLimit_ReturnsBody()
  {
    var codec = NewCodec(out _);
    var payload = await codec.EncodeAsync(new byte[ShareConstants.MaxDecompressedBodyBytes], CancellationToken.None);

    codec.TryDecode(payload)!.Body.Should().HaveCount(ShareConstants.MaxDecompressedBodyBytes);
  }

  [Fact]
  public void Signer_TrustedKeyWithWrongLength_Throws()
  {
    var create = () => new ShareSigner(new InMemorySecureStorage(), StorageKey, [new byte[32]]);

    create.Should().Throw<ArgumentException>();
  }

  [Fact]
  public async Task Fingerprint_HasEightGroupsOfFourHexCharacters()
  {
    NewCodec(out var signer);

    var fingerprint = await signer.GetPublicKeyFingerprintAsync(CancellationToken.None);

    fingerprint.Should().MatchRegex("^([0-9A-F]{4}-){7}[0-9A-F]{4}$");
  }

  [Fact]
  public async Task ShareUri_RoundTrip_ReturnsSamePayload()
  {
    var codec = NewCodec(out _);
    var payload = await codec.EncodeAsync(Body, CancellationToken.None);

    var uri = SharePayloadCodec.BuildShareUri("burncalc", "chart", payload);

    uri.Should().StartWith("burncalc://chart?d=");
    SharePayloadCodec.TryReadShareUri(uri, "burncalc", "chart").Should().Equal(payload);
  }

  [Theory]
  [InlineData("other://chart?d=AQID")]
  [InlineData("burncalc://agent?d=AQID")]
  [InlineData("burncalc://chart")]
  [InlineData("burncalc://chart?d=***")]
  [InlineData("not a uri")]
  [InlineData("")]
  public void ShareUri_WrongOrBroken_ReturnsNull(string uri)
  {
    SharePayloadCodec.TryReadShareUri(uri, "burncalc", "chart").Should().BeNull();
  }
}
