namespace CodeSoupCafe.Maui.Controls;

/// <summary>How one menu item lays out its icon and title.</summary>
public enum NavigationMenuItemSize
{
  /// <summary>Icon over a small caption, fixed width. For a thin tool bar.</summary>
  Compact = 0,

  /// <summary>Icon left, title right, fills the width. For a phone flyout and the popover rows.</summary>
  Row = 1,

  /// <summary>Thumb-sized square, icon over title. For a wide screen.</summary>
  Card = 2,
}

/// <summary>How a list or a strip picks the item size.</summary>
public enum NavigationMenuSizeMode
{
  /// <summary>From the container's own measured width.</summary>
  Auto = 0,
  Compact = 1,
  Row = 2,
  Card = 3,
}
