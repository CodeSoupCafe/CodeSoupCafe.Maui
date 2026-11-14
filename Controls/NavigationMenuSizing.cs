namespace CodeSoupCafe.Maui.Controls;

/// <summary>Picks the item size from a container width. No device idiom: a fold or a split screen changes the width at run time.</summary>
public static class NavigationMenuSizing
{
  public const double DefaultCompactMaxWidth = 96;
  public const double DefaultCardMinWidth = 360;

  public const double CompactItemWidth = 68;
  public const double CardItemMinSize = 96;
  public const double CardItemMaxSize = 180;
  public const double CardsPerRow = 4;
  public const double CompactIconSize = 24;
  public const double RowIconSize = 24;
  public const double CardIconSize = 32;
  public const double CardIconMaxSize = 56;

  /// <summary>Under compactMaxWidth gives Compact, from cardMinWidth up gives Card, between gives Row. A zero or unmeasured width gives Row.</summary>
  public static NavigationMenuItemSize ForWidth(double width, double compactMaxWidth = DefaultCompactMaxWidth, double cardMinWidth = DefaultCardMinWidth)
  {
    if (width <= 0)
    {
      return NavigationMenuItemSize.Row;
    }

    if (width < compactMaxWidth)
    {
      return NavigationMenuItemSize.Compact;
    }

    return width >= cardMinWidth ? NavigationMenuItemSize.Card : NavigationMenuItemSize.Row;
  }

  /// <summary>A fixed mode gives its size; Auto measures.</summary>
  public static NavigationMenuItemSize Resolve(NavigationMenuSizeMode mode, double width, double compactMaxWidth, double cardMinWidth) => mode switch
  {
    NavigationMenuSizeMode.Compact => NavigationMenuItemSize.Compact,
    NavigationMenuSizeMode.Row => NavigationMenuItemSize.Row,
    NavigationMenuSizeMode.Card => NavigationMenuItemSize.Card,
    _ => ForWidth(width, compactMaxWidth, cardMinWidth),
  };

  /// <summary>The card side grows with the list width, so a large tablet gets larger cards. About four fit in a row.</summary>
  public static double CardSideFor(double width, double spacing) => Math.Clamp(width / CardsPerRow - spacing, CardItemMinSize, CardItemMaxSize);

  /// <summary>The card icon grows with the card side.</summary>
  public static double CardIconSizeFor(double cardSide) => Math.Clamp(cardSide / 3, CardIconSize, CardIconMaxSize);

  public static double IconSizeFor(NavigationMenuItemSize size) => size == NavigationMenuItemSize.Card ? CardIconSize : size == NavigationMenuItemSize.Compact ? CompactIconSize : RowIconSize;
}
