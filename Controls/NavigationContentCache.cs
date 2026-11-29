namespace CodeSoupCafe.Maui.Controls;

/// <summary>The built content views of a NavigationMenu. A link that keeps its content is built one time and shown again as it was.</summary>
public sealed class NavigationContentCache
{
  private readonly Dictionary<NavigationLink, (Func<View> CreateContent, View View)> keptViews = new(ReferenceEqualityComparer.Instance);

  /// <summary>The kept view of the link. Null when none is built, or when the link has a new CreateContent since the build.</summary>
  public View? KeptViewFor(NavigationLink link) =>
    keptViews.TryGetValue(link, out var kept) && ReferenceEquals(kept.CreateContent, link.CreateContent) ? kept.View : null;

  /// <summary>The kept view, or a new view. A new view is kept when the link keeps its content. Null for a link without content.</summary>
  public View? ViewFor(NavigationLink link)
  {
    if (KeptViewFor(link) is { } keptView)
    {
      return keptView;
    }

    if (link.CreateContent is not { } createContent)
    {
      return null;
    }

    var view = createContent();
    if (link.KeepsContent)
    {
      keptViews[link] = (createContent, view);
    }

    return view;
  }

  /// <summary>The first link, in menu order, that keeps its content and has no kept view yet. Null when all are built.</summary>
  public NavigationLink? NextToBuild(IEnumerable<NavigationLink>? items) =>
    NavigationMenuOrder.Arrange(items).FirstOrDefault(link => link.HasContent && link.KeepsContent && KeptViewFor(link) is null);

  /// <summary>The first kept view, in menu order, that has no platform view yet. A tap on its link then shows it without building any platform view.</summary>
  public View? NextWithoutPlatformView(IEnumerable<NavigationLink>? items) =>
    NavigationMenuOrder.Arrange(items).Select(KeptViewFor).FirstOrDefault(view => view is { Handler: null });

  /// <summary>Drops the kept views of links that left the menu.</summary>
  public void KeepOnly(IEnumerable<NavigationLink>? items)
  {
    var current = new HashSet<NavigationLink>(items ?? [], ReferenceEqualityComparer.Instance);
    foreach (var link in keptViews.Keys.Where(link => !current.Contains(link)).ToList())
    {
      _ = keptViews.Remove(link);
    }
  }
}
