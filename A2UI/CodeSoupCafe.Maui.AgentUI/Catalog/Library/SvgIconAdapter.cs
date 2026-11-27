namespace CodeSoupCafe.Maui.AgentUI.Catalog.Library;

using System.Globalization;
using System.Security;
using System.Text.Json.Nodes;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.Controls;
using Microsoft.Extensions.Logging;
using SkiaSharp;

/// <summary>The basic Icon drawn with SvgIcon: a Material name or an svgPath, tinted with the theme text color.</summary>
public sealed class SvgIconAdapter : ComponentAdapter<SvgIcon>
{
  public override string ComponentName => BasicComponent.Icon;

  protected override SvgIcon CreateView(ComponentContext context)
  {
    var icon = new SvgIcon { IconSize = BasicTheme.IconSize, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Center };
    icon.SetAppThemeColor(SvgIcon.TintColorProperty, BasicTheme.TextLight, BasicTheme.TextDark);
    return icon;
  }

  protected override void UpdateView(SvgIcon view, ComponentContext context)
  {
    var markup = IconSvg.FromIconName(context.Resolve(context.Node[BasicProperty.Name]), context);
    if (markup is null)
    {
      context.Logger.LogWarning("[A2UI] Icon {ComponentId} names no known icon", context.Node.Id);
    }

    if (view.Source != markup)
    {
      view.Source = markup;
    }
  }
}

/// <summary>Inline SVG for an A2UI icon name. SvgIcon and ToggleIconButton draw it.</summary>
public static class IconSvg
{
  // Material Symbols use the view box 0 -960 960 960.
  private const string MaterialViewBox = "0 -960 960 960";

  /// <summary>The markup for a resolved Icon name: a Material name, or an object with an svgPath. Null when it names no icon.</summary>
  public static string? FromIconName(JsonNode? name, ComponentContext context)
  {
    ArgumentNullException.ThrowIfNull(context);
    return name switch
    {
      JsonObject custom when context.ResolveString(custom[BasicProperty.SvgPath]) is { } svgPath => FromSvgPath(svgPath),
      JsonValue value when value.TryGetValue<string>(out var materialName) => FromMaterialName(materialName),
      _ => null,
    };
  }

  public static string? FromMaterialName(string name) =>
    MaterialIconPaths.ByName.TryGetValue(name, out var data) ? FromMaterialPath(data) : null;

  /// <summary>Path data drawn in the Material Symbols view box.</summary>
  public static string FromMaterialPath(string pathData) => Markup(MaterialViewBox, pathData);

  /// <summary>An svgPath has no view box, so the path's own bounds are the view box. Null when the path draws nothing.</summary>
  public static string? FromSvgPath(string data)
  {
    using var path = SKPath.ParseSvgPathData(data);
    if (path is null || path.IsEmpty)
    {
      return null;
    }

    var bounds = path.TightBounds;
    var viewBox = string.Create(CultureInfo.InvariantCulture, $"{bounds.Left} {bounds.Top} {Math.Max(bounds.Width, 1)} {Math.Max(bounds.Height, 1)}");
    return Markup(viewBox, data);
  }

  private static string Markup(string viewBox, string pathData) =>
    $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{viewBox}\"><path d=\"{SecurityElement.Escape(pathData)}\"/></svg>";
}
