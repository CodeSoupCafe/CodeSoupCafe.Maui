namespace CodeSoupCafe.Maui.Controls;

using Microsoft.Maui.Controls.Shapes;

/// <summary>A colored corner triangle with an InfoButton inside it. Put it in a row Grid; it sits in the row's top-right corner, or the card's corner when the row is flush with it.</summary>
public class InfoNotch : ContentView
{
  public const string StyleKey = "CscInfoNotchStyle";
  public const string IconStyleKey = "CscInfoNotchIconStyle";
  public const double Side = 32;
  public const double ButtonSide = 24;

  public static readonly BindableProperty TextProperty = BindableProperty.Create(
    nameof(Text),
    typeof(string),
    typeof(InfoNotch),
    propertyChanged: (bindable, _, value) => ((InfoNotch)bindable).button.Text = (string?)value);

  // The tap area covers only the corner, so it stays clear of the row's controls.
  private readonly InfoButton button = new()
  {
    WidthRequest = ButtonSide,
    HeightRequest = ButtonSide,
    HorizontalOptions = LayoutOptions.End,
    VerticalOptions = LayoutOptions.Start,
    IconSize = 13,
    Padding = new Thickness(7, 4, 4, 7),
    MinimumWidthRequest = 0,
    MinimumHeightRequest = 0,
  };

  public InfoNotch()
  {
    HorizontalOptions = LayoutOptions.End;
    VerticalOptions = LayoutOptions.Start;
    WidthRequest = Side;
    HeightRequest = Side;
    button.SetDynamicResource(StyleProperty, IconStyleKey);
    var corner = new Polygon { Points = [new Point(0, 0), new Point(Side, 0), new Point(Side, Side)], InputTransparent = true };
    corner.SetDynamicResource(StyleProperty, StyleKey);
    Content = new Grid { Children = { corner, button } };
    Loaded += (_, _) => PlaceInCorner(Parent as Grid);
  }

  public string? Text
  {
    get => (string?)GetValue(TextProperty);
    set => SetValue(TextProperty, value);
  }

  /// <summary>The margin that moves the notch from inside the row's padding to the corner. It also cancels the padding of each layout up to the nearest Border, on each edge where the row is flush with it.</summary>
  public static Thickness CornerMarginFor(Grid? row)
  {
    if (row is null)
    {
      return default;
    }

    var top = row.Padding.Top;
    var right = row.Padding.Right;
    var extraTop = 0d;
    var extraRight = 0d;
    var atTop = true;
    var atRight = true;
    View child = row;
    for (var parent = row.Parent; parent is not null; child = (View)parent, parent = parent.Parent)
    {
      if (parent is Border border)
      {
        return new Thickness(0, -(top + (atTop ? extraTop + border.Padding.Top : 0)), -(right + (atRight ? extraRight + border.Padding.Right : 0)), 0);
      }

      if (parent is not Layout layout || !TryEdges(layout, child, out var isTop, out var isRight))
      {
        break;
      }

      atTop &= isTop;
      atRight &= isRight;
      extraTop += child.Margin.Top + layout.Padding.Top;
      extraRight += child.Margin.Right + layout.Padding.Right;
    }

    // No card around the row: only the row's own padding is cancelled.
    return new Thickness(0, -top, -right, 0);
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
    Margin = CornerMarginFor(row);
    LetCardDrawOverflow(row);
  }

  // Android clips a card's content to the content bounds, which would cut the notch out of the padding. iOS does not clip.
  private static void LetCardDrawOverflow(Grid? row)
  {
#if ANDROID
    for (var parent = row?.Parent; parent is not null; parent = parent.Parent)
    {
      if (parent is Border border)
      {
        (border.Handler?.PlatformView as Android.Views.ViewGroup)?.SetClipChildren(false);
        return;
      }
    }
#endif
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
