namespace CodeSoupCafe.Maui.Controls;

using System.Windows.Input;

/// <summary>Header and list until a link with content is picked. Then a strip at the top and that link's content under it. A swipe on the content moves to the neighbor link with content.</summary>
public class NavigationMenu : ContentView
{
  public static readonly BindableProperty ItemsProperty = BindableProperty.Create(
    nameof(Items),
    typeof(IEnumerable<NavigationLink>),
    typeof(NavigationMenu),
    propertyChanged: (bindable, _, value) => ((NavigationMenu)bindable).OnItemsChanged((IEnumerable<NavigationLink>?)value));

  public static readonly BindableProperty SelectedItemProperty = BindableProperty.Create(
    nameof(SelectedItem),
    typeof(NavigationLink),
    typeof(NavigationMenu),
    defaultBindingMode: BindingMode.TwoWay,
    propertyChanged: (bindable, _, value) => ((NavigationMenu)bindable).OnSelectedItemChanged((NavigationLink?)value));

  public static readonly BindableProperty HeaderProperty = BindableProperty.Create(
    nameof(Header),
    typeof(View),
    typeof(NavigationMenu),
    propertyChanged: (bindable, _, value) => ((NavigationMenu)bindable).headerHost.Content = (View?)value);

  private static readonly BindablePropertyKey IsCollapsedPropertyKey = BindableProperty.CreateReadOnly(
    nameof(IsCollapsed),
    typeof(bool),
    typeof(NavigationMenu),
    false,
    propertyChanged: (bindable, _, _) => ((NavigationMenu)bindable).ApplyCollapsed());

  public static readonly BindableProperty IsCollapsedProperty = IsCollapsedPropertyKey.BindableProperty;

  public static readonly BindableProperty CompactMaxWidthProperty = BindableProperty.Create(
    nameof(CompactMaxWidth),
    typeof(double),
    typeof(NavigationMenu),
    NavigationMenuSizing.DefaultCompactMaxWidth,
    propertyChanged: (bindable, _, value) => ((NavigationMenu)bindable).list.CompactMaxWidth = (double)value);

  public static readonly BindableProperty CardMinWidthProperty = BindableProperty.Create(
    nameof(CardMinWidth),
    typeof(double),
    typeof(NavigationMenu),
    NavigationMenuSizing.DefaultCardMinWidth,
    propertyChanged: (bindable, _, value) => ((NavigationMenu)bindable).list.CardMinWidth = (double)value);

  private readonly ContentView headerHost = new();
  private readonly NavigationMenuList list = new() { SizeMode = NavigationMenuSizeMode.Auto, SelectionMode = SelectionMode.None, VerticalOptions = LayoutOptions.Fill };
  private readonly NavigationMenuStrip strip = new() { SizeMode = NavigationMenuSizeMode.Compact, SelectionMode = SelectionMode.None, IsVisible = false };
  private readonly TabSwipeHost swipeHost = new() { IsVisible = false, VerticalOptions = LayoutOptions.Fill };
  // Row 0 holds the header or the strip; row 1 holds the list or the content. Only one of each pair is visible.
  private readonly Grid root = new() { RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)] };

  public NavigationMenu()
  {
    list.ItemTapped += (_, link) => OnLinkTapped(link);
    strip.ItemTapped += (_, link) => OnLinkTapped(link);
    strip.SetBinding(NavigationMenuStrip.SelectedItemProperty, new Binding(nameof(SelectedItem), source: this));
    swipeHost.SwipeLeftCommand = new Command(() => SelectedItem = NeighborWithContent(Items, SelectedItem, 1));
    swipeHost.SwipeRightCommand = new Command(() => SelectedItem = NeighborWithContent(Items, SelectedItem, -1));
    ExpandCommand = new Command(() => SelectedItem = null);
    root.Add(headerHost, 0, 0);
    root.Add(strip, 0, 0);
    root.Add(list, 0, 1);
    root.Add(swipeHost, 0, 1);
    Content = root;
    ApplyCollapsed();
  }

  public IEnumerable<NavigationLink>? Items
  {
    get => (IEnumerable<NavigationLink>?)GetValue(ItemsProperty);
    set => SetValue(ItemsProperty, value);
  }

  /// <summary>The link whose content shows. Null shows the header and the full list.</summary>
  public NavigationLink? SelectedItem
  {
    get => (NavigationLink?)GetValue(SelectedItemProperty);
    set => SetValue(SelectedItemProperty, value);
  }

  /// <summary>Shown above the list while expanded, such as the banner. Hidden while collapsed.</summary>
  public View? Header
  {
    get => (View?)GetValue(HeaderProperty);
    set => SetValue(HeaderProperty, value);
  }

  /// <summary>True while a link's content shows under the strip.</summary>
  public bool IsCollapsed
  {
    get => (bool)GetValue(IsCollapsedProperty);
    private set => SetValue(IsCollapsedPropertyKey, value);
  }

  /// <summary>Under this width the expanded list shows Compact items.</summary>
  public double CompactMaxWidth
  {
    get => (double)GetValue(CompactMaxWidthProperty);
    set => SetValue(CompactMaxWidthProperty, value);
  }

  /// <summary>From this width the expanded list shows Card items.</summary>
  public double CardMinWidth
  {
    get => (double)GetValue(CardMinWidthProperty);
    set => SetValue(CardMinWidthProperty, value);
  }

  /// <summary>Shows the header and the full list again.</summary>
  public ICommand ExpandCommand { get; }

  /// <summary>The next link with content in the direction, skipping links that only run a command. The current link when there is none.</summary>
  public static NavigationLink? NeighborWithContent(IEnumerable<NavigationLink>? items, NavigationLink? current, int direction)
  {
    var links = (items ?? []).ToList();
    var index = current is null ? (direction > 0 ? -1 : links.Count) : links.IndexOf(current);
    for (var next = index + Math.Sign(direction); next >= 0 && next < links.Count; next += Math.Sign(direction))
    {
      if (links[next].HasContent)
      {
        return links[next];
      }
    }

    return current;
  }

  private void OnItemsChanged(IEnumerable<NavigationLink>? items)
  {
    list.Items = items;
    strip.Items = items;
  }

  // A link with content selects; a second tap on the selected link expands. A link without content only runs its command.
  private void OnLinkTapped(NavigationLink link)
  {
    if (!link.HasContent)
    {
      return;
    }

    SelectedItem = ReferenceEquals(link, SelectedItem) ? null : link;
  }

  private void OnSelectedItemChanged(NavigationLink? selected)
  {
    swipeHost.Content = selected?.CreateContent?.Invoke();
    IsCollapsed = swipeHost.Content is not null;
  }

  private void ApplyCollapsed()
  {
    var collapsed = IsCollapsed;
    headerHost.IsVisible = !collapsed;
    list.IsVisible = !collapsed;
    strip.IsVisible = collapsed;
    swipeHost.IsVisible = collapsed;
  }
}
