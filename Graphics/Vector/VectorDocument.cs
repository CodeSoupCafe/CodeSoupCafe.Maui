namespace CodeSoupCafe.Maui.Graphics.Vector;

using System.Security.Cryptography;
using SkiaSharp;

/// <summary>Loaded vector content. A document has a hit tester or it does not; that is the only difference between sources.</summary>
public sealed record VectorDocument(SKPicture Picture, SKRect Bounds, string ContentHash, IVectorHitTester? HitTester)
{
  /// <summary>A document for a picture with no hit tester. The content hash is the SHA-256 of the serialized picture.</summary>
  public static VectorDocument FromPicture(SKPicture picture)
  {
    ArgumentNullException.ThrowIfNull(picture);
    if (picture.CullRect.Width <= 0 || picture.CullRect.Height <= 0)
    {
      throw new InvalidDataException("The picture has no size, so there is nothing to draw.");
    }

    using var data = picture.Serialize();
    return new VectorDocument(picture, picture.CullRect, Convert.ToHexString(SHA256.HashData(data.AsSpan())), null);
  }
}

/// <summary>Finds elements in picture space.</summary>
public interface IVectorHitTester
{
  /// <summary>The id of the topmost element at the point, or of its nearest parent with an id. Null when no element with an id is there.</summary>
  string? FindElementAt(SKPoint picturePoint);

  bool TryGetElementBounds(string elementId, out SKRect bounds);
}

/// <summary>Where vector content comes from (Strategy).</summary>
public interface IVectorSource
{
  Task<VectorDocument> LoadAsync(CancellationToken cancellationToken);
}
