namespace CodeSoupCafe.Maui.Controls;

/// <summary>Where a popover menu goes inside its root. All values are in root units; the result is the menu's top-left corner.</summary>
internal static class MenuPlacementCalculator
{
  internal const double AnchorGap = 4;

  // Four and a half rows: the half row shows that the list scrolls, and the menu stays in thumb reach.
  internal const double MaxVisibleRows = 4.5;

  /// <summary>The menu height for a list of rows: all rows up to MaxVisibleRows, then the list scrolls. Never taller than the root.</summary>
  internal static double CappedHeight(double fullHeight, int rowCount, double chromeHeight, double rootHeight)
  {
    var rowsHeight = Math.Max(0, fullHeight - chromeHeight);
    var cap = rowCount > MaxVisibleRows ? chromeHeight + rowsHeight / rowCount * MaxVisibleRows : fullHeight;
    return Math.Min(cap, rootHeight);
  }

  /// <summary>Below the anchor, right edges lined up, so the menu grows to the left; above it when it does not fit below. It stays inside the root.</summary>
  internal static Point BelowAnchor(Rect anchorInRoot, Size menu, Size root)
  {
    // A tall anchor can run past the viewport; its visible part decides the placement.
    var anchorTop = Math.Clamp(anchorInRoot.Top, 0, root.Height);
    var anchorBottom = Math.Clamp(anchorInRoot.Bottom, 0, root.Height);
    return new Point(
      ClampLeft(anchorInRoot.Right - menu.Width, menu.Width, root.Width),
      TopFor(anchorTop, anchorBottom, menu.Height, root.Height));
  }

  /// <summary>Just below and to the right of the touch, flipped above where the root ends. A touch off screen is pulled onto it.</summary>
  internal static Point AtTouch(Point touchInRoot, Size menu, Size root)
  {
    var touchTop = Math.Clamp(touchInRoot.Y, 0, root.Height);
    return new Point(
      ClampLeft(touchInRoot.X, menu.Width, root.Width),
      TopFor(touchTop, touchTop, menu.Height, root.Height));
  }

  // Below when the menu fits there, else above; a menu taller than the free space is pushed on screen.
  internal static double TopFor(double anchorTop, double anchorBottom, double menuHeight, double rootHeight)
  {
    var below = anchorBottom + AnchorGap;
    if (below + menuHeight <= rootHeight)
    {
      return below;
    }

    var above = anchorTop - AnchorGap - menuHeight;
    return Math.Max(0, Math.Min(above, rootHeight - menuHeight));
  }

  internal static double ClampLeft(double left, double menuWidth, double rootWidth) =>
    Math.Clamp(left, 0, Math.Max(0, rootWidth - menuWidth));
}
