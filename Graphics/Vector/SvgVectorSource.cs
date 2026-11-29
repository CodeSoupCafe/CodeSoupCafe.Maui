namespace CodeSoupCafe.Maui.Graphics.Vector;

using System.Text;
using SkiaSharp;
using Svg.Skia;

/// <summary>SVG from bytes, a stream, or inline markup. The parse goes through SvgPictureCache, and the document can hit test.</summary>
public sealed class SvgVectorSource : IVectorSource
{
  private readonly Func<CancellationToken, Task<byte[]>> readBytes;

  private SvgVectorSource(Func<CancellationToken, Task<byte[]>> readBytes)
  {
    this.readBytes = readBytes;
  }

  public static SvgVectorSource FromBytes(byte[] svgBytes)
  {
    ArgumentNullException.ThrowIfNull(svgBytes);
    return new SvgVectorSource(_ => Task.FromResult(svgBytes));
  }

  public static SvgVectorSource FromMarkup(string markup)
  {
    ArgumentNullException.ThrowIfNull(markup);
    return FromBytes(Encoding.UTF8.GetBytes(markup));
  }

  /// <summary>The stream opens on each load and is read to the end.</summary>
  public static SvgVectorSource FromStream(Func<CancellationToken, Task<Stream>> openStream)
  {
    ArgumentNullException.ThrowIfNull(openStream);
    return new SvgVectorSource(async cancellationToken =>
    {
      await using var stream = await openStream(cancellationToken);
      using var memory = new MemoryStream();
      await stream.CopyToAsync(memory, cancellationToken);
      return memory.ToArray();
    });
  }

  public async Task<VectorDocument> LoadAsync(CancellationToken cancellationToken)
  {
    var bytes = await readBytes(cancellationToken);
    cancellationToken.ThrowIfCancellationRequested();
    var entry = SvgPictureCache.GetOrParseEntry(bytes);
    var picture = entry.Svg.Picture;
    if (picture is null || picture.CullRect.Width <= 0 || picture.CullRect.Height <= 0)
    {
      throw new InvalidDataException("The SVG has nothing to draw.");
    }

    return new VectorDocument(picture, picture.CullRect, entry.ContentHash, new SvgVectorHitTester(entry.Svg));
  }
}

/// <summary>Hit tests an SVG through the Svg.Skia retained scene graph. Calls lock the SKSvg, because the cache shares it.</summary>
public sealed class SvgVectorHitTester(SKSvg svg) : IVectorHitTester
{
  public string? FindElementAt(SKPoint picturePoint)
  {
    lock (svg.Sync)
    {
      for (var element = svg.HitTestTopmostElement(new ShimSkiaSharp.SKPoint(picturePoint.X, picturePoint.Y)); element is not null; element = element.Parent)
      {
        if (!string.IsNullOrEmpty(element.ID))
        {
          return element.ID;
        }
      }

      return null;
    }
  }

  public bool TryGetElementBounds(string elementId, out SKRect bounds)
  {
    ArgumentNullException.ThrowIfNull(elementId);
    lock (svg.Sync)
    {
      if (svg.TryGetRetainedSceneNodeById(elementId, out var node) && node is not null)
      {
        var transformed = node.TransformedBounds;
        bounds = new SKRect(transformed.Left, transformed.Top, transformed.Right, transformed.Bottom);
        return true;
      }
    }

    bounds = SKRect.Empty;
    return false;
  }
}
