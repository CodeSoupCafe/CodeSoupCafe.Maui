namespace CodeSoupCafe.Maui.AgentUI.Catalog.Basic;

using System.Text.Json.Nodes;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;

/// <summary>Text with the simple Markdown of the basic catalog: headings, emphasis, code, and lists. No HTML, images, or links.</summary>
public sealed class TextAdapter : ComponentAdapter<Label>
{
  public override string ComponentName => BasicComponent.Text;

  protected override Label CreateView(ComponentContext context) => new() { LineBreakMode = LineBreakMode.WordWrap };

  protected override void UpdateView(Label view, ComponentContext context)
  {
    if (context.Literal(BasicProperty.Variant) == BasicValue.Caption)
    {
      view.FontSize = BasicTheme.CaptionFontSize;
      view.SetAppThemeColor(Label.TextColorProperty, BasicTheme.MutedLight, BasicTheme.MutedDark);
    }
    else
    {
      view.ClearValue(Label.FontSizeProperty);
      view.SetAppThemeColor(Label.TextColorProperty, BasicTheme.TextLight, BasicTheme.TextDark);
    }

    view.FormattedText = MarkdownText.ToFormattedString(context.String(BasicProperty.Text) ?? string.Empty);
  }
}

/// <summary>Turns simple Markdown into spans. Markdig parses; this only maps the blocks and inlines it finds.</summary>
public static class MarkdownText
{
  private const string ListBullet = "• ";
  private const string LineSeparator = "\n";

  private static readonly double[] HeadingFontSizes = [22, 20, 18, 16, 15, 14];

  public static FormattedString ToFormattedString(string markdown)
  {
    var formatted = new FormattedString();
    var isFirstBlock = true;
    foreach (var block in Markdown.Parse(markdown))
    {
      AppendBlock(block, formatted, ref isFirstBlock);
    }

    return formatted;
  }

  private static void AppendBlock(Block block, FormattedString formatted, ref bool isFirstBlock)
  {
    switch (block)
    {
      case HeadingBlock heading:
        StartBlock(formatted, ref isFirstBlock);
        AppendInlines(heading.Inline, formatted, new SpanStyle(Bold: true, FontSize: HeadingFontSizes[Math.Clamp(heading.Level, 1, HeadingFontSizes.Length) - 1]));
        break;

      case ParagraphBlock paragraph:
        StartBlock(formatted, ref isFirstBlock);
        AppendInlines(paragraph.Inline, formatted, default);
        break;

      case ListBlock list:
        var number = int.TryParse(list.OrderedStart, out var start) ? start : 1;
        foreach (var item in list.OfType<ListItemBlock>())
        {
          StartBlock(formatted, ref isFirstBlock);
          formatted.Spans.Add(new Span { Text = list.IsOrdered ? $"{number++}. " : ListBullet });
          var isFirstInItem = true;
          foreach (var child in item)
          {
            if (!isFirstInItem)
            {
              formatted.Spans.Add(new Span { Text = LineSeparator });
            }

            isFirstInItem = false;
            if (child is LeafBlock { Inline: { } inline })
            {
              AppendInlines(inline, formatted, default);
            }
          }
        }

        break;

      case LeafBlock { Inline: null } leaf when leaf.Lines.Count > 0:
        StartBlock(formatted, ref isFirstBlock);
        formatted.Spans.Add(new Span { Text = leaf.Lines.ToString() });
        break;

      case ContainerBlock container:
        foreach (var child in container)
        {
          AppendBlock(child, formatted, ref isFirstBlock);
        }

        break;
    }
  }

  private static void StartBlock(FormattedString formatted, ref bool isFirstBlock)
  {
    if (!isFirstBlock)
    {
      formatted.Spans.Add(new Span { Text = LineSeparator });
    }

    isFirstBlock = false;
  }

  private static void AppendInlines(ContainerInline? container, FormattedString formatted, SpanStyle style)
  {
    for (var inline = container?.FirstChild; inline is not null; inline = inline.NextSibling)
    {
      switch (inline)
      {
        case LiteralInline literal:
          formatted.Spans.Add(style.ToSpan(literal.Content.ToString()));
          break;
        case CodeInline code:
          formatted.Spans.Add(style.ToSpan(code.Content));
          break;
        case LineBreakInline:
          formatted.Spans.Add(new Span { Text = LineSeparator });
          break;
        case EmphasisInline emphasis:
          AppendInlines(emphasis, formatted, emphasis.DelimiterCount >= 2 ? style with { Bold = true } : style with { Italic = true });
          break;
        case ContainerInline nested:
          AppendInlines(nested, formatted, style);
          break;
      }
    }
  }

  private readonly record struct SpanStyle(bool Bold = false, bool Italic = false, double? FontSize = null)
  {
    public Span ToSpan(string text)
    {
      var span = new Span { Text = text, FontAttributes = (Bold ? FontAttributes.Bold : FontAttributes.None) | (Italic ? FontAttributes.Italic : FontAttributes.None) };
      if (FontSize is { } size)
      {
        span.FontSize = size;
      }

      return span;
    }
  }
}

/// <summary>An image from an http or https URL, or an app image by file name.</summary>
public sealed class ImageAdapter : ComponentAdapter<ImageAdapter.BoundImage>
{
  private const string DefaultFit = "fill";
  private const string DefaultVariant = "mediumFeature";

  private static readonly IReadOnlyDictionary<string, Aspect> Aspects = new Dictionary<string, Aspect>(StringComparer.Ordinal)
  {
    ["contain"] = Aspect.AspectFit,
    ["cover"] = Aspect.AspectFill,
    ["fill"] = Aspect.Fill,
    ["none"] = Aspect.Center,
    ["scaleDown"] = Aspect.AspectFit,
  };

  private static readonly IReadOnlyDictionary<string, double> Heights = new Dictionary<string, double>(StringComparer.Ordinal)
  {
    ["icon"] = 24,
    ["avatar"] = 40,
    ["smallFeature"] = 64,
    ["mediumFeature"] = 120,
    ["largeFeature"] = 200,
    ["header"] = 160,
  };

  public override string ComponentName => BasicComponent.Image;

  protected override BoundImage CreateView(ComponentContext context) => new();

  protected override void UpdateView(BoundImage view, ComponentContext context)
  {
    var url = context.String(BasicProperty.Url);
    if (url != view.LoadedUrl)
    {
      view.LoadedUrl = url;
      view.Source = MediaSource.ImageFrom(url);
    }

    view.Aspect = Aspects.GetValueOrDefault(context.Literal(BasicProperty.Fit) ?? DefaultFit, Aspect.Fill);
    var variant = context.Literal(BasicProperty.Variant) ?? DefaultVariant;
    var height = Heights.GetValueOrDefault(variant, Heights[DefaultVariant]);
    view.HeightRequest = height;
    var isSquare = variant == BasicValue.Avatar || height <= BasicTheme.IconSize;
    view.WidthRequest = isSquare ? height : -1;
    view.Clip = variant == BasicValue.Avatar ? new EllipseGeometry(new Point(height / 2, height / 2), height / 2, height / 2) : null;
    SemanticProperties.SetDescription(view, context.String(BasicProperty.Description));
  }

  public sealed class BoundImage : Image
  {
    public string? LoadedUrl { get; set; }
  }
}

/// <summary>A Material icon by catalog name, or an svgPath, drawn with a stock MAUI Path.</summary>
public sealed class IconAdapter : ComponentAdapter<Path>
{
  public override string ComponentName => BasicComponent.Icon;

  protected override Path CreateView(ComponentContext context) => IconPath.Create();

  protected override void UpdateView(Path view, ComponentContext context)
  {
    switch (context.Resolve(context.Node[BasicProperty.Name]))
    {
      case JsonObject custom when context.ResolveString(custom[BasicProperty.SvgPath]) is { } svgPath:
        IconPath.SetSvgPath(view, svgPath);
        break;
      case JsonValue value when value.TryGetValue<string>(out var name) && IconPath.TrySetMaterial(view, name):
        break;
      default:
        context.Logger.LogWarning("[A2UI] Icon {ComponentId} names no known icon", context.Node.Id);
        view.Data = null;
        break;
    }
  }
}

/// <summary>Icon paths for any adapter that needs a glyph.</summary>
public static class IconPath
{
  // Material Symbols use the view box 0 -960 960 960; this maps it onto 24 x 24.
  private static readonly Matrix MaterialToIcon = new(BasicTheme.IconSize / 960, 0, 0, BasicTheme.IconSize / 960, 0, BasicTheme.IconSize);
  private static readonly PathGeometryConverter GeometryConverter = new();

  public static Path Create()
  {
    var path = new Path
    {
      WidthRequest = BasicTheme.IconSize,
      HeightRequest = BasicTheme.IconSize,
      HorizontalOptions = LayoutOptions.Start,
      VerticalOptions = LayoutOptions.Center,
    };
    path.SetAppTheme<Brush>(Shape.FillProperty, new SolidColorBrush(BasicTheme.TextLight), new SolidColorBrush(BasicTheme.TextDark));
    return path;
  }

  public static Path CreateMaterial(string name)
  {
    var path = Create();
    TrySetMaterial(path, name);
    return path;
  }

  public static bool TrySetMaterial(Path path, string name)
  {
    if (!MaterialIconPaths.ByName.TryGetValue(name, out var data))
    {
      return false;
    }

    path.Data = (Geometry?)GeometryConverter.ConvertFromInvariantString(data);
    path.Aspect = Stretch.None;
    path.RenderTransform = new MatrixTransform { Matrix = MaterialToIcon };
    return true;
  }

  // An svgPath has no view box, so it scales to fit the icon size.
  public static void SetSvgPath(Path path, string data)
  {
    path.Data = (Geometry?)GeometryConverter.ConvertFromInvariantString(data);
    path.Aspect = Stretch.Uniform;
    path.RenderTransform = null;
  }
}

/// <summary>A one-pixel line across or down.</summary>
public sealed class DividerAdapter : ComponentAdapter<BoxView>
{
  private const double Thickness = 1;

  public override string ComponentName => BasicComponent.Divider;

  protected override BoxView CreateView(ComponentContext context)
  {
    var line = new BoxView();
    line.SetAppThemeColor(BoxView.ColorProperty, BasicTheme.OutlineLight, BasicTheme.OutlineDark);
    return line;
  }

  protected override void UpdateView(BoxView view, ComponentContext context)
  {
    var isVertical = context.Literal(BasicProperty.Axis) == BasicValue.Vertical;
    view.HeightRequest = isVertical ? -1 : Thickness;
    view.WidthRequest = isVertical ? Thickness : -1;
    view.HorizontalOptions = isVertical ? LayoutOptions.Center : LayoutOptions.Fill;
    view.VerticalOptions = isVertical ? LayoutOptions.Fill : LayoutOptions.Center;
  }
}

/// <summary>Sources for agent URLs. Only http and https reach the network; a bare file name is an app image; every other absolute URI is refused.</summary>
public static class MediaSource
{
  public static ImageSource? ImageFrom(string? url)
  {
    if (string.IsNullOrWhiteSpace(url))
    {
      return null;
    }

    if (TryGetWebUri(url, out var webUri))
    {
      return ImageSource.FromUri(webUri);
    }

    return IsAppImageName(url) ? ImageSource.FromFile(url) : null;
  }

  public static bool TryGetWebUri(string? url, out Uri uri) =>
    Uri.TryCreate(url, UriKind.Absolute, out uri!) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

  // A file name with no folder and no scheme, as an app image is named.
  private static bool IsAppImageName(string url) =>
    !Uri.TryCreate(url, UriKind.Absolute, out _) && url.IndexOfAny(['/', '\\', ':']) < 0;
}
