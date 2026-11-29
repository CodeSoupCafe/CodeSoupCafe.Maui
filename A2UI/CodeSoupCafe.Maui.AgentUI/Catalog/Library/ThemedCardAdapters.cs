namespace CodeSoupCafe.Maui.AgentUI.Catalog.Library;

using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Catalogs;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;

/// <summary>The names of the card themes, as a component's theme property gives them.</summary>
public static class CardThemeName
{
  public const string Ticket = "ticket";
  public const string Receipt = "receipt";
  public const string Travel = "travel";
  public const string Weather = "weather";
  public const string Health = "health";
  public const string Money = "money";
  public const string Event = "event";
  public const string Place = "place";
  public const string Recipe = "recipe";
  public const string Score = "score";
  public const string Contact = "contact";
  public const string Info = "info";
}

/// <summary>The look of a card header: a solid glyph on a tile in the accent color, and the accent for the label column.</summary>
public sealed record CardTheme(string Name, string GlyphPath, Color AccentLight, Color AccentDark)
{
  public string GlyphMarkup => IconSvg.FromMaterialPath(GlyphPath);
}

/// <summary>The card themes by name. Every theme draws the same way; only its record differs.</summary>
public static class CardThemeCatalog
{
  public const string DefaultName = CardThemeName.Info;

  // Glyphs: Material Symbols Outlined, filled (Apache License 2.0, Google), view box 0 -960 960 960.
  private static readonly CardTheme[] Themes =
  [
    new(CardThemeName.Ticket, "M480-283q12 0 21-9t9-21q0-12-9-21t-21-9q-12 0-21 9t-9 21q0 12 9 21t21 9Zm0-167q12 0 21-9t9-21q0-12-9-21t-21-9q-12 0-21 9t-9 21q0 12 9 21t21 9Zm0-167q12 0 21-9t9-21q0-12-9-21t-21-9q-12 0-21 9t-9 21q0 12 9 21t21 9Zm340 457H140q-25 0-42.5-17.5T80-220v-153q37-8 61.5-37.5T166-480q0-40-24.5-70T80-587v-153q0-25 17.5-42.5T140-800h680q25 0 42.5 17.5T880-740v153q-37 7-61.5 37T794-480q0 40 24.5 69.5T880-373v153q0 25-17.5 42.5T820-160Z", Color.FromArgb("#C2185B"), Color.FromArgb("#F48FB1")),
    new(CardThemeName.Receipt, "M222-80q-43.75 0-74.37-30.63Q117-141.25 117-185v-125h127v-570l59.8 60 59.8-60 59.8 60 59.8-60 59.8 60 60-60 60 60 60-60 60 60 60-60v695q0 43.75-30.62 74.37Q781.75-80 738-80H222Zm514.5-60q19.5 0 31.5-12.5t12-32.5v-611H307v536h390v75q0 20 10 32.5t29.5 12.5ZM360-642v-60h240v60H360Zm0 134v-60h240v60H360Zm333-134q-12 0-21-9t-9-21q0-12 9-21t21-9q12 0 21 9t9 21q0 12-9 21t-21 9Zm0 129q-12 0-21-9t-9-21q0-12 9-21t21-9q12 0 21 9t9 21q0 12-9 21t-21 9Z", Color.FromArgb("#6D4C41"), Color.FromArgb("#BCAAA4")),
    new(CardThemeName.Travel, "M285-80v-83l124-86v-172L80-288v-102l329-231v-188q0-29 21-50t50-21q29 0 50 21t21 50v188l329 231v102L551-421v172l123 86v83l-194-59-195 59Z", Color.FromArgb("#3949AB"), Color.FromArgb("#9FA8DA")),
    new(CardThemeName.Weather, "M240-180q-58 0-99-41t-41-99q0-58 41-99t99-41q39 0 71.5 21t47.5 57l18 41h44q33 0 56 24t23 57q0 33-23.5 56.5T420-180H240Zm318-73q0-61-41-104.5T416-401q-20-56-68-89t-108-30q14-88 82.5-144T480-720q100 0 170 70t70 170q0 78-44.5 140T558-253ZM450-770v-150h60v150h-60Zm256 106-42-43 106-106 42 43-106 106Zm64 214v-60h150v60H770Zm1 302L665-254l43-43 106 106-43 43ZM254-664 148-770l42-42 106 106-42 42Z", Color.FromArgb("#00838F"), Color.FromArgb("#80DEEA")),
    new(CardThemeName.Health, "M140-160q-24 0-42-18t-18-42v-230h221l72 144q4 8 11.5 12t15.5 4q8 0 15.5-4t11.5-12l133-266 53 106q4 8 11.5 12t15.5 4h240v230q0 24-18 42t-42 18H140ZM80-510v-230q0-24 18-42t42-18h680q24 0 42 18t18 42v230H659l-72-143q-4-8-11.5-11.5T560-668q-8 0-15.5 3.5T533-653L400-388l-53-106q-4-8-11.5-12t-15.5-4H80Z", Color.FromArgb("#D93025"), Color.FromArgb("#F28B82")),
    new(CardThemeName.Money, "M100-160q-24.75 0-42.37-17.63Q40-195.25 40-220v-460h60v460h700v60H100Zm120-120q-24.75 0-42.37-17.63Q160-315.25 160-340v-400q0-24.75 17.63-42.38Q195.25-800 220-800h640q24.75 0 42.38 17.62Q920-764.75 920-740v400q0 24.75-17.62 42.37Q884.75-280 860-280H220Zm100-60q0-42-29-71t-71-29v100h100Zm440 0h100v-100q-42 0-71 29t-29 71Zm-220-80q50 0 85-35t35-85q0-50-35-85t-85-35q-50 0-85 35t-35 85q0 50 35 85t85 35ZM220-640q42 0 71-29t29-71H220v100Zm640 0v-100H760q0 42 29 71t71 29Z", Color.FromArgb("#188038"), Color.FromArgb("#81C995")),
    new(CardThemeName.Event, "M596.82-220Q556-220 528-248.18q-28-28.19-28-69Q500-358 528.18-386q28.19-28 69-28Q638-414 666-385.82q28 28.19 28 69Q694-276 665.82-248q-28.19 28-69 28ZM180-80q-24 0-42-18t-18-42v-620q0-24 18-42t42-18h65v-60h65v60h340v-60h65v60h65q24 0 42 18t18 42v620q0 24-18 42t-42 18H180Zm0-60h600v-430H180v430Z", Color.FromArgb("#1A73E8"), Color.FromArgb("#8AB4F8")),
    new(CardThemeName.Place, "M480.09-490q28.91 0 49.41-20.59 20.5-20.59 20.5-49.5t-20.59-49.41q-20.59-20.5-49.5-20.5t-49.41 20.59q-20.5 20.59-20.5 49.5t20.59 49.41q20.59 20.5 49.5 20.5ZM480-80Q319-217 239.5-334.5T160-552q0-150 96.5-239T480-880q127 0 223.5 89T800-552q0 100-79.5 217.5T480-80Z", Color.FromArgb("#7B1FA2"), Color.FromArgb("#CE93D8")),
    new(CardThemeName.Recipe, "M390-120v-130H80v-60h310q24.75 0 42.38 17.62Q450-274.75 450-250v130h-60Zm120 0v-130q0-24.75 17.63-42.38Q545.25-310 570-310h310v60H570v130h-60ZM230-370q-45.83 0-77.92-32.08Q120-434.17 120-480v-180h720v180q0 45.83-32.08 77.92Q775.83-370 730-370H230ZM120-700v-60h250v-50q0-12.75 8.63-21.38Q387.25-840 400-840h160q12.75 0 21.38 8.62Q590-822.75 590-810v50h250v60H120Z", Color.FromArgb("#D84315"), Color.FromArgb("#FFAB91")),
    new(CardThemeName.Score, "M298-120v-60h152v-148q-54-11-96-46.5T296-463q-74-8-125-60t-51-125v-44q0-25 17.5-42.5T180-752h104v-88h392v88h104q25 0 42.5 17.5T840-692v44q0 73-51 125t-125 60q-16 53-58 88.5T510-328v148h152v60H298Zm-14-406v-166H180v44q0 45 29.5 78.5T284-526Zm392 0q45-10 74.5-43.5T780-648v-44H676v166Z", Color.FromArgb("#B06000"), Color.FromArgb("#FDD663")),
    new(CardThemeName.Contact, "M480-481q-66 0-108-42t-42-108q0-66 42-108t108-42q66 0 108 42t42 108q0 66-42 108t-108 42ZM160-160v-94q0-38 19-65t49-41q67-30 128.5-45T480-420q62 0 123 15.5T731-360q31 14 50 41t19 65v94H160Z", Color.FromArgb("#00796B"), Color.FromArgb("#80CBC4")),
    new(CardThemeName.Info, "M453-280h60v-240h-60v240Zm26.98-314q14.02 0 23.52-9.2T513-626q0-14.45-9.48-24.22-9.48-9.78-23.5-9.78t-23.52 9.78Q447-640.45 447-626q0 13.6 9.48 22.8 9.48 9.2 23.5 9.2Zm.29 514q-82.74 0-155.5-31.5Q252-143 197.5-197.5t-86-127.34Q80-397.68 80-480.5t31.5-155.66Q143-709 197.5-763t127.34-85.5Q397.68-880 480.5-880t155.66 31.5Q709-817 763-763t85.5 127Q880-563 880-480.27q0 82.74-31.5 155.5Q817-252 763-197.68q-54 54.31-127 86Q563-80 480.27-80Z", Color.FromArgb("#5F6368"), Color.FromArgb("#9AA0A6")),
  ];

  public static IReadOnlyDictionary<string, CardTheme> ByName { get; } = Themes.ToDictionary(theme => theme.Name, StringComparer.Ordinal);

  public static IReadOnlyList<string> Names { get; } = Themes.Select(theme => theme.Name).ToArray();

  public static CardTheme Default => ByName[DefaultName];

  /// <summary>The theme property of a component schema: one of the names, as a literal.</summary>
  public static JsonObject ThemeSchema() => new()
  {
    ["type"] = "string",
    ["enum"] = new JsonArray(Names.Select(name => (JsonNode)JsonValue.Create(name)).ToArray()),
    ["description"] = "The header glyph and color. Pick the one that matches what the card shows, such as ticket for a movie or concert ticket.",
  };

  /// <summary>The theme a component names. A value that is not a listed name, such as a binding, reports an error and shows no header.</summary>
  public static CardTheme? Resolve(ComponentContext context, CardTheme? whenAbsent)
  {
    ArgumentNullException.ThrowIfNull(context);
    var node = context.Node[LibraryProperty.Theme];
    if (node is null)
    {
      return whenAbsent;
    }

    if (node is JsonValue value && value.TryGetValue<string>(out var name) && ByName.TryGetValue(name, out var theme))
    {
      return theme;
    }

    context.ReportError(A2UIErrorCodes.ValidationFailed, $"The theme {node.ToJsonString()} is not one of {string.Join(", ", Names)}, as a literal name.");
    return null;
  }
}

/// <summary>A tinted band with the theme glyph on a tile and the title beside it.</summary>
public sealed class CardThemeHeaderView : Grid
{
  private const double TileSize = 40;
  private const double TileCornerRadius = 10;
  private const double TitleFontSize = 16;
  private const float BandAlphaLight = 0.12f;
  private const float BandAlphaDark = 0.18f;

  public CardThemeHeaderView()
  {
    Padding = new Thickness(BasicTheme.CardPadding, BasicTheme.CardPadding * 0.75);
    ColumnSpacing = BasicTheme.CardPadding * 0.75;
    ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)];
    Glyph.SetAppThemeColor(SvgIcon.TintColorProperty, BasicTheme.CardLight, BasicTheme.CardDark);
    Title.SetAppThemeColor(Label.TextColorProperty, BasicTheme.TextLight, BasicTheme.TextDark);
    Tile.Content = Glyph;
    this.Add(Tile, 0, 0);
    this.Add(Title, 1, 0);
  }

  public Border Tile { get; } = new()
  {
    WidthRequest = TileSize,
    HeightRequest = TileSize,
    StrokeThickness = 0,
    StrokeShape = new RoundRectangle { CornerRadius = TileCornerRadius },
    VerticalOptions = LayoutOptions.Center,
  };

  public SvgIcon Glyph { get; } = new() { IconSize = BasicTheme.IconSize, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };

  public Label Title { get; } = new() { FontSize = TitleFontSize, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.WordWrap };

  public CardTheme? ShownTheme { get; private set; }

  public void Show(CardTheme theme, string? title)
  {
    if (!ReferenceEquals(ShownTheme, theme))
    {
      ShownTheme = theme;
      Glyph.Source = theme.GlyphMarkup;
      Tile.SetAppThemeColor(VisualElement.BackgroundColorProperty, theme.AccentLight, theme.AccentDark);
      this.SetAppThemeColor(VisualElement.BackgroundColorProperty, theme.AccentLight.WithAlpha(BandAlphaLight), theme.AccentDark.WithAlpha(BandAlphaDark));
    }

    Title.Text = title;
    Title.IsVisible = !string.IsNullOrEmpty(title);
  }
}

/// <summary>A rounded, outlined card with an optional theme header over its body. Card and Table both draw on it.</summary>
public class ThemedCardView : Border
{
  public ThemedCardView()
  {
    Padding = 0;
    StrokeThickness = 1;
    StrokeShape = new RoundRectangle { CornerRadius = BasicTheme.CardCornerRadius };
    this.SetAppThemeColor(VisualElement.BackgroundColorProperty, BasicTheme.CardLight, BasicTheme.CardDark);
    this.SetAppTheme<Brush>(Border.StrokeProperty, new SolidColorBrush(BasicTheme.OutlineLight), new SolidColorBrush(BasicTheme.OutlineDark));
    Header.IsVisible = false;
    Content = new VerticalStackLayout { Children = { Header, Body } };
  }

  public CardThemeHeaderView Header { get; } = new();

  public ContentView Body { get; } = new() { Padding = BasicTheme.CardPadding };

  /// <summary>A theme shows the header; none hides it, so the card looks like a plain card.</summary>
  public void ShowHeader(CardTheme? theme, string? title)
  {
    Header.IsVisible = theme is not null;
    if (theme is not null)
    {
      Header.Show(theme, title);
    }
  }
}

/// <summary>The Card on ThemedCardView: its children in a column, under an optional theme and title header.</summary>
public sealed class ThemedCardAdapter : ComponentAdapter<ThemedCardView>
{
  private static readonly Lazy<JsonObject> CardSchema = new(BuildSchema);

  public override string ComponentName => BasicComponent.Card;

  public override JsonObject Schema => (JsonObject)CardSchema.Value.DeepClone();

  protected override ThemedCardView CreateView(ComponentContext context)
  {
    var card = new ThemedCardView();
    card.Body.Content = new VerticalStackLayout { Spacing = BasicTheme.Spacing };
    return card;
  }

  protected override void UpdateView(ThemedCardView view, ComponentContext context)
  {
    var title = context.String(LibraryProperty.Title);
    view.ShowHeader(CardThemeCatalog.Resolve(context, whenAbsent: string.IsNullOrEmpty(title) ? null : CardThemeCatalog.Default), title);
    ViewPlacement.SetChildren((VerticalStackLayout)view.Body.Content, context.Children(BasicProperty.Children).Select(child => child.View).ToArray());
  }

  // A small model lists a card's facts as its children; one child forced it to invent a wrapper it often left out.
  private static JsonObject BuildSchema()
  {
    var schema = BasicCatalogDocument.ComponentDefinition(BasicComponent.Card);
    var properties = (JsonObject)schema["properties"]!;
    properties.Remove(BasicProperty.Child);
    properties[BasicProperty.Children] = CommonSchema.Reference("ChildList", "The ids of the components the card shows, top to bottom. Each id needs its own component.");
    properties[LibraryProperty.Theme] = CardThemeCatalog.ThemeSchema();
    properties[LibraryProperty.Title] = CommonSchema.Reference("DynamicString", "An optional title in the theme header.");
    schema["required"] = new JsonArray("component", BasicProperty.Children);
    return schema;
  }
}

/// <summary>Table on ThemedCardView: an optional theme header and rows of cells. One component holds the whole table.</summary>
public sealed class TableAdapter : ComponentAdapter<TableAdapter.TableView>
{
  private static readonly Lazy<JsonObject> TableSchema = new(BuildSchema);

  public override string ComponentName => LibraryComponent.Table;

  public override JsonObject Schema => (JsonObject)TableSchema.Value.DeepClone();

  protected override TableView CreateView(ComponentContext context) => new();

  protected override void UpdateView(TableView view, ComponentContext context)
  {
    // No theme and no title hides the header, the same as the Card; the rows keep the default accent.
    var title = context.String(LibraryProperty.Title);
    var theme = CardThemeCatalog.Resolve(context, whenAbsent: string.IsNullOrEmpty(title) ? null : CardThemeCatalog.Default);
    view.ShowHeader(theme, title);
    var rows = new List<IReadOnlyList<string>>();
    switch (context.Resolve(context.Node[LibraryProperty.Rows]))
    {
      case JsonArray items:
        foreach (var item in items)
        {
          if (item is JsonArray cells)
          {
            rows.Add(cells.Select(cell => DynamicValueResolver.ToText(cell) ?? string.Empty).ToArray());
          }
          else
          {
            context.ReportError(A2UIErrorCodes.ValidationFailed, "Each row must be a list of cells, such as [\"Seat\", \"H7\"].");
          }
        }

        break;
      case null:
        break;
      default:
        context.ReportError(A2UIErrorCodes.ValidationFailed, "The rows must be a list of rows.");
        break;
    }

    view.Show(rows, theme ?? CardThemeCatalog.Default);
  }

  private static JsonObject BuildSchema() => new()
  {
    ["type"] = "object",
    ["description"] = "A themed card of facts in rows, such as a ticket, a receipt, a booking, a score, or a forecast. One component holds the title and every row.",
    ["properties"] = new JsonObject
    {
      ["component"] = new JsonObject { ["const"] = LibraryComponent.Table },
      [LibraryProperty.Theme] = CardThemeCatalog.ThemeSchema(),
      [LibraryProperty.Title] = CommonSchema.Reference("DynamicString", "The title in the theme header."),
      [LibraryProperty.Rows] = new JsonObject
      {
        ["description"] = "The rows. Each row is a list of cells, such as [\"Seat\", \"H7\"]. Or a binding to a list of rows in the data model.",
        ["oneOf"] = new JsonArray(
          new JsonObject
          {
            ["type"] = "array",
            ["items"] = new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "string" } },
          },
          new JsonObject { ["$ref"] = "common_types.json#/$defs/DataBinding" }),
      },
      ["weight"] = CommonSchema.Weight(),
    },
    ["required"] = new JsonArray("component", LibraryProperty.Rows),
  };

  /// <summary>The card with a grid of cells as its body: a rule between rows, the first cell in the theme accent.</summary>
  public sealed class TableView : ThemedCardView
  {
    private const double RowSpacing = 10;
    private const double ColumnSpacing = 12;

    private readonly Grid grid = new() { RowSpacing = RowSpacing, ColumnSpacing = ColumnSpacing };

    public TableView() => Body.Content = grid;

    /// <summary>Every cell label, row by row.</summary>
    public IReadOnlyList<Label> Cells => grid.Children.OfType<Label>().ToArray();

    public int ShownRowCount { get; private set; }

    public void Show(IReadOnlyList<IReadOnlyList<string>> rows, CardTheme accent)
    {
      grid.Children.Clear();
      grid.RowDefinitions.Clear();
      grid.ColumnDefinitions.Clear();
      ShownRowCount = rows.Count;
      var columnCount = Math.Max(1, rows.Select(row => row.Count).DefaultIfEmpty(0).Max());
      for (var column = 0; column < columnCount; column++)
      {
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
      }

      // The first cell of each row takes the accent, so the labels read as one column.
      var gridRow = 0;
      foreach (var row in rows)
      {
        if (gridRow > 0)
        {
          AddRule(gridRow++, columnCount);
        }

        AddRow(gridRow++, row, (accent.AccentLight, accent.AccentDark), (BasicTheme.TextLight, BasicTheme.TextDark));
      }
    }

    private void AddRow(int gridRow, IReadOnlyList<string> cells, (Color Light, Color Dark) firstColors, (Color Light, Color Dark) otherColors)
    {
      grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
      for (var column = 0; column < cells.Count; column++)
      {
        var cell = new Label
        {
          Text = cells[column],
          FontAttributes = column == 0 ? FontAttributes.Bold : FontAttributes.None,
          LineBreakMode = LineBreakMode.WordWrap,
          HorizontalTextAlignment = column == 0 ? TextAlignment.Start : TextAlignment.End,
        };

        var (light, dark) = column == 0 ? firstColors : otherColors;
        cell.SetAppThemeColor(Label.TextColorProperty, light, dark);
        grid.Add(cell, column, gridRow);
      }
    }

    private void AddRule(int gridRow, int columnCount)
    {
      grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
      var rule = new BoxView { HeightRequest = 1 };
      rule.SetAppThemeColor(BoxView.ColorProperty, BasicTheme.OutlineLight, BasicTheme.OutlineDark);
      grid.Add(rule, 0, gridRow);
      Grid.SetColumnSpan(rule, columnCount);
    }
  }
}
