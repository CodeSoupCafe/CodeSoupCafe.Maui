namespace AgentUI.Sample.Planner;

using System.Globalization;
using System.Security;
using System.Text;
using SkiaSharp;

/// <summary>Draws rooms as one SVG floor plan, with one group per room id, in a light or a dark palette.</summary>
public static class FloorPlanSvg
{
  private const int PlanWidth = 1200;
  private const int PlanHeight = 800;
  private const int GridStep = 20;
  private const float AccentShare = 0.3f;

  private static readonly Palette Light = new(new SKColor(0xFA, 0xFA, 0xFA), new SKColor(0xE0, 0xE0, 0xE0), new SKColor(0x26, 0x32, 0x38));
  private static readonly Palette Dark = new(new SKColor(0x1F, 0x1C, 0x27), new SKColor(0x2F, 0x2A, 0x3D), new SKColor(0xEC, 0xE8, 0xF6));

  // Many grid lines give the picture enough paths to show that it stays sharp at every scale.
  public static string Build(IReadOnlyList<PlannerRoom> rooms, bool isDark)
  {
    ArgumentNullException.ThrowIfNull(rooms);
    var palette = isDark ? Dark : Light;
    var svg = new StringBuilder();
    svg.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {PlanWidth} {PlanHeight}\">");
    svg.Append(CultureInfo.InvariantCulture, $"<rect x=\"0\" y=\"0\" width=\"{PlanWidth}\" height=\"{PlanHeight}\" fill=\"{Hex(palette.Paper)}\"/>");
    for (var x = 0; x <= PlanWidth; x += GridStep)
    {
      svg.Append(CultureInfo.InvariantCulture, $"<line x1=\"{x}\" y1=\"0\" x2=\"{x}\" y2=\"{PlanHeight}\" stroke=\"{Hex(palette.Grid)}\" stroke-width=\"0.5\"/>");
    }

    for (var y = 0; y <= PlanHeight; y += GridStep)
    {
      svg.Append(CultureInfo.InvariantCulture, $"<line x1=\"0\" y1=\"{y}\" x2=\"{PlanWidth}\" y2=\"{y}\" stroke=\"{Hex(palette.Grid)}\" stroke-width=\"0.5\"/>");
    }

    foreach (var room in rooms)
    {
      var accent = SKColor.Parse(room.AccentColor);
      svg.Append(CultureInfo.InvariantCulture, $"<g id=\"{SecurityElement.Escape(room.Id)}\"><rect x=\"{room.X}\" y=\"{room.Y}\" width=\"{room.Width}\" height=\"{room.Height}\" rx=\"8\" fill=\"{Hex(Blend(accent, palette.Paper))}\" stroke=\"{Hex(accent)}\" stroke-width=\"4\"/>");
      svg.Append(CultureInfo.InvariantCulture, $"<text x=\"{room.X + 16}\" y=\"{room.Y + 40}\" font-family=\"sans-serif\" font-size=\"28\" fill=\"{Hex(palette.Ink)}\">{SecurityElement.Escape(room.Name)}</text></g>");
    }

    svg.Append("</svg>");
    return svg.ToString();
  }

  private static SKColor Blend(SKColor accent, SKColor paper) =>
    new(Mix(accent.Red, paper.Red), Mix(accent.Green, paper.Green), Mix(accent.Blue, paper.Blue));

  private static byte Mix(byte accent, byte paper) => (byte)Math.Round((accent * AccentShare) + (paper * (1 - AccentShare)));

  private static string Hex(SKColor color) => $"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}";

  private sealed record Palette(SKColor Paper, SKColor Grid, SKColor Ink);
}
