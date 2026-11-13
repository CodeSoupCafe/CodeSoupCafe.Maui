namespace CodeSoupCafe.Maui.Sharing;

/// <summary>What a share payload signature proves. A valid signature means "unchanged since its key signed it", not who signed.</summary>
public enum ShareTrustStatus
{
  Tampered = 1,
  Signed = 2,
  Trusted = 3
}
