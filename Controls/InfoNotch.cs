namespace CodeSoupCafe.Maui.Controls;

using Microsoft.Maui.Controls.Shapes;

/// <summary>A colored corner triangle with an InfoButton in it. Put it in a row Grid; it sits in the row's top-right corner, or the card's corner when the row is flush with it.</summary>
public class InfoNotch : ContentView
{
  public const string StyleKey = "CscInfoNotchStyle";
  public const string IconStyleKey = "CscInfoNotchIconStyle";
  public const double Side = 32;
  public const double IconSide = 13;
  public const double IconInset = 4;

  // The button's tap box. Its sides are the minimum touch target.
  public const double TapSide = InfoButton.MinimumTapSize;

  // The negative bottom margin that keeps the tap box from making the row taller than the triangle does.
  public const double TapOverhang = TapSide - Side;

  public static readonly BindableProperty TextProperty = BindableProperty.Create(
    nameof(Text),
    typeof(string),
    typeof(InfoNotch),
    propertyChanged: (bindable, _, value) => ((InfoNotch)bindable).button.Text = (string?)value);

  // How far a layout was stretched into its parent's top and right padding, so a later pass undoes it before it stretches again.
  private static readonly BindableProperty StretchProperty = BindableProperty.CreateAttached(
    "Stretch",
    typeof(Thickness),
    typeof(InfoNotch),
    default(Thickness));

  // The icon stays in the triangle's corner; the padding grows the tap box down and left around it.
  private readonly InfoButton button = new()
  {
    WidthRequest = TapSide,
    HeightRequest = TapSide,
    HorizontalOptions = LayoutOptions.End,
    VerticalOptions = LayoutOptions.Start,
    IconSize = IconSide,
    Padding = new Thickness(TapSide - IconInset - IconSide, IconInset, IconInset, TapSide - IconInset - IconSide),
    MinimumWidthRequest = 0,
    MinimumHeightRequest = 0,
  };

  public InfoNotch()
  {
    HorizontalOptions = LayoutOptions.End;
    VerticalOptions = LayoutOptions.Start;
    WidthRequest = TapSide;
    HeightRequest = TapSide;
    button.SetDynamicResource(StyleProperty, IconStyleKey);
    var corner = new Polygon
    {
      Points = [new Point(0, 0), new Point(Side, 0), new Point(Side, Side)],
      WidthRequest = Side,
      HeightRequest = Side,
      HorizontalOptions = LayoutOptions.End,
      VerticalOptions = LayoutOptions.Start,
      InputTransparent = true,
    };
    corner.SetDynamicResource(StyleProperty, StyleKey);
    Content = new Grid { Children = { corner, button } };
    Loaded += (_, _) => PlaceInCorner(Parent as Grid);
  }

  public string? Text
  {
    get => (string?)GetValue(TextProperty);
    set => SetValue(TextProperty, value);
  }

  /// <summary>Stretches the row, and each layout above it up to the nearest Border, into its parent's padding on each edge where it is flush. The content stays in place. The row then owns the card's corner, so the whole tap box gets touches; a phone sends no touch to the part of a view outside its parent.</summary>
  public static void StretchRowToCorner(Grid? row)
  {
    if (row is null)
    {
      return;
    }

    var levels = new List<(Layout Child, bool AtTop, bool AtRight)>();
    var reachedCard = false;
    Layout child = row;
    for (var parent = row.Parent; parent is not null; parent = parent.Parent)
    {
      if (parent is Border)
      {
        levels.Add((child, true, true));
        reachedCard = true;
        break;
      }

      if (parent is not Layout layout || !TryEdges(layout, child, out var isTop, out var isRight))
      {
        break;
      }

      levels.Add((child, isTop, isRight));
      child = layout;
    }

    // Without a card there is no corner to reach, so the row keeps its own padding.
    if (!reachedCard)
    {
      levels.Clear();
    }

    foreach (var level in levels)
    {
      Unstretch(level.Child);
    }

    // Outermost first, so each layout's padding is final before its child reaches into it.
    for (var index = levels.Count - 1; index >= 0; index--)
    {
      Stretch(levels[index]);
    }
  }

  /// <summary>The margin that moves the notch from inside the row's padding to the row's corner. Call StretchRowToCorner first, so the row's corner is the card's corner.</summary>
  public static Thickness CornerMarginFor(Grid? row) =>
    row is null ? default : new Thickness(0, -row.Padding.Top, -row.Padding.Right, -TapOverhang);

  private static void Stretch((Layout Child, bool AtTop, bool AtRight) level)
  {
    var child = level.Child;
    var parentPadding = child.Parent switch
    {
      Border border => border.Padding,
      Layout layout => layout.Padding,
      _ => default,
    };
    var top = level.AtTop ? parentPadding.Top + child.Margin.Top : 0;
    var right = level.AtRight ? parentPadding.Right + child.Margin.Right : 0;
    child.Margin = new Thickness(child.Margin.Left, child.Margin.Top - top, child.Margin.Right - right, child.Margin.Bottom);
    child.Padding = new Thickness(child.Padding.Left, child.Padding.Top + top, child.Padding.Right + right, child.Padding.Bottom);
    child.SetValue(StretchProperty, new Thickness(0, top, right, 0));
  }

  private static void Unstretch(Layout child)
  {
    var applied = (Thickness)child.GetValue(StretchProperty);
    child.Margin = new Thickness(child.Margin.Left, child.Margin.Top + applied.Top, child.Margin.Right + applied.Right, child.Margin.Bottom);
    child.Padding = new Thickness(child.Padding.Left, child.Padding.Top - applied.Top, child.Padding.Right - applied.Right, child.Padding.Bottom);
    child.SetValue(StretchProperty, default(Thickness));
  }

  // Which edges of the layout the child touches. False for a layout whose placement is not known here.
  private static bool TryEdges(Layout layout, View child, out bool isTop, out bool isRight)
  {
    switch (layout)
    {
      case Grid grid:
        isTop = Grid.GetRow(child) == 0;
        isRight = Grid.GetColumn(child) + Grid.GetColumnSpan(child) >= Math.Max(1, grid.ColumnDefinitions.Count);
        return true;
      case VerticalStackLayout:
      case StackLayout { Orientation: StackOrientation.Vertical }:
        isTop = layout.Children.IndexOf(child) == 0;
        isRight = true;
        return true;
      default:
        isTop = false;
        isRight = false;
        return false;
    }
  }

  private void PlaceInCorner(Grid? row)
  {
    StretchRowToCorner(row);
    Margin = CornerMarginFor(row);
  }

  // The notch spans every column of its row.
  protected override void OnParentSet()
  {
    base.OnParentSet();

    if (Parent is null)
    {
      return;
    }

    var row = Parent as Grid
      ?? throw new InvalidOperationException("InfoNotch must be a direct child of a row Grid.");
    Grid.SetColumnSpan(this, Math.Max(1, row.ColumnDefinitions.Count));
    Grid.SetRow(this, 0);
    Margin = CornerMarginFor(row);
  }
}
