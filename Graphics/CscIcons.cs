namespace CodeSoupCafe.Maui.Graphics;

using System.Reflection;

/// <summary>SVG icons embedded in this library. Pass a constant as an SvgIcon or SvgButton Source.</summary>
public static class CscIcons
{
  public const string Scheme = "csc-icon:";

  public const string MoreVertical = Scheme + "ellipsis_v_icon.svg";
  public const string MoreHorizontal = Scheme + "ellipsis_h_icon.svg";
  public const string Writing = Scheme + "writing_icon.svg";
  public const string ZoomToArea = Scheme + "four_corners_arrows_line_icon.svg";
  public const string Eye = Scheme + "eye_scanning_icon.svg";
  public const string Moon = Scheme + "moon_icon.svg";
  public const string ForwardArrow = Scheme + "forward_arrow_icon.svg";
  public const string BackArrow = Scheme + "back_arrow_icon.svg";
  public const string Reload = Scheme + "reload_line_icon.svg";
  public const string RecycleBin = Scheme + "recycle_bin_line_icon.svg";
  public const string Close = Scheme + "close_round_line_icon.svg";
  public const string Share = Scheme + "share_round_line_icon.svg";
  public const string QrCodeScan = Scheme + "qr_code_scan_icon.svg";
  public const string Pin = Scheme + "pin_icon.svg";
  public const string Info = Scheme + "info_circle_icon.svg";

  private const string ResourcePrefix = "CodeSoupCafe.Maui.Icons.";

  public static bool IsLibraryIcon(string source) => source.StartsWith(Scheme, StringComparison.Ordinal);

  /// <summary>Opens an embedded icon. Throws when the library has no such icon.</summary>
  public static Stream Open(string source)
  {
    var resourceName = ResourcePrefix + source[Scheme.Length..];

    return typeof(CscIcons).GetTypeInfo().Assembly.GetManifestResourceStream(resourceName)
      ?? throw new InvalidOperationException($"CodeSoupCafe.Maui has no embedded icon {resourceName}");
  }
}
