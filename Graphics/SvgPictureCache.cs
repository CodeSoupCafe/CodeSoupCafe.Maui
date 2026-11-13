namespace CodeSoupCafe.Maui.Graphics;

using System.Collections.Concurrent;
using System.Security.Cryptography;
using SkiaSharp;
using Svg.Skia;

/// <summary>Parses each distinct SVG once into an SKPicture. The key is the SHA-256 of the bytes. A tint is applied at draw time, so it is not part of the key.</summary>
public static class SvgPictureCache
{
  private static readonly ConcurrentDictionary<string, Lazy<SKSvg>> entries = new();

  /// <summary>The picture for these bytes, parsed on the first call only. Null when the SVG has nothing to draw.</summary>
  public static SKPicture? GetOrParse(byte[] svgBytes)
  {
    ArgumentNullException.ThrowIfNull(svgBytes);
    var key = Convert.ToHexString(SHA256.HashData(svgBytes));
    return entries.GetOrAdd(key, _ => new Lazy<SKSvg>(() => Parse(svgBytes))).Value.Picture;
  }

  // The SKSvg owns its picture, so the cache keeps the SKSvg alive.
  private static SKSvg Parse(byte[] svgBytes)
  {
    var svg = new SKSvg();
    using var stream = new MemoryStream(svgBytes, writable: false);
    svg.Load(stream);
    return svg;
  }
}
