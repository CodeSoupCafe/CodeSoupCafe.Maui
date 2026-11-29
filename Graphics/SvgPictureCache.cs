namespace CodeSoupCafe.Maui.Graphics;

using System.Collections.Concurrent;
using System.Security.Cryptography;
using SkiaSharp;
using Svg.Skia;

/// <summary>One parsed SVG. The key is the SHA-256 of the bytes; the SKSvg owns the picture.</summary>
public sealed record SvgPictureEntry(string ContentHash, SKSvg Svg);

/// <summary>Parses each distinct SVG once into an SKPicture. The key is the SHA-256 of the bytes. A tint is applied at draw time, so it is not part of the key.</summary>
public static class SvgPictureCache
{
  private static readonly ConcurrentDictionary<string, Lazy<SvgPictureEntry>> entries = new();

  /// <summary>The picture for these bytes, parsed on the first call only. Null when the SVG has nothing to draw.</summary>
  public static SKPicture? GetOrParse(byte[] svgBytes) => GetOrParseEntry(svgBytes).Svg.Picture;

  /// <summary>The parsed SVG and its content hash, parsed on the first call only. Hit testing uses the SKSvg.</summary>
  public static SvgPictureEntry GetOrParseEntry(byte[] svgBytes)
  {
    ArgumentNullException.ThrowIfNull(svgBytes);
    var key = Convert.ToHexString(SHA256.HashData(svgBytes));
    return entries.GetOrAdd(key, _ => new Lazy<SvgPictureEntry>(() => new SvgPictureEntry(key, Parse(svgBytes)))).Value;
  }

  // The cache keeps the SKSvg alive because the SKSvg owns its picture.
  private static SKSvg Parse(byte[] svgBytes)
  {
    var svg = new SKSvg();
    using var stream = new MemoryStream(svgBytes, writable: false);
    svg.Load(stream);
    return svg;
  }
}
