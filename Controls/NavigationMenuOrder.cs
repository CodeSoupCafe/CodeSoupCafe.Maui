namespace CodeSoupCafe.Maui.Controls;

/// <summary>The order a menu shows its links: pinned links by PinOrder, then the other links in source order.</summary>
public static class NavigationMenuOrder
{
  /// <summary>The sort is stable, so links with the same pin state and PinOrder keep their source order.</summary>
  public static IReadOnlyList<NavigationLink> Arrange(IEnumerable<NavigationLink>? links) =>
    (links ?? [])
      .OrderBy(link => link.IsPinned ? 0 : 1)
      .ThenBy(link => link.IsPinned ? link.PinOrder : 0)
      .ToList();

  /// <summary>True when the change can move the link to a new place.</summary>
  public static bool ChangesOrder(string? propertyName) =>
    propertyName is nameof(NavigationLink.IsPinned) or nameof(NavigationLink.PinOrder);
}
