namespace CodeSoupCafe.Maui.Controls;

using System.Collections.Specialized;

/// <summary>Menu items in a horizontal scroll. Chevrons show when the items are wider than the view. A tap selects the item and scrolls it into view.</summary>
public class NavigationMenuStrip : ContentView
{
  public const string ChevronStyleKey = "CscMenuStripChevronStyle";
  private const string LeftChevronText = "‹";
  private const string RightChevronText = "›";
  private const double ChevronShowAt = 6;

  public static readonly BindableProperty ItemsProperty = BindableProperty.Create(
    nameof(Items),
    typeof(IEnumerable<NavigationLink>),
    typeof(NavigationMenuStrip),
    propertyChanged: (bindable, oldValue, newValue) => ((NavigationMenuStrip)bindable).OnItemsChanged(oldValue as IEnumerable<NavigationLink>, newValue as IEnumerable<NavigationLink>));

  public static readonly BindableProperty TrailingItemsProperty = BindableProperty.Create(
    nameof(TrailingItems),
    typeof(IEnumerable<NavigationLink>),
    typeof(NavigationMenuStrip),
    propertyChanged: (bindable, oldValue, newValue) => ((NavigationMenuStrip)bindable).OnItemsChanged(oldValue as IEnumerable<NavigationLink>, newValue as IEnumerable<NavigationLink>));

  public static readonly BindableProperty SelectedItemProperty = BindableProperty.Create(
    nameof(SelectedItem),
    typeof(NavigationLink),
    typeof(NavigationMenuStrip),
    defaultBindingMode: BindingMode.TwoWay,
    propertyChanged: (bindable, _, _) => ((NavigationMenuStrip)bindable).ApplySelection());

  public static readonly BindableProperty SelectionModeProperty = BindableProperty.Create(
    nameof(SelectionMode),
    typeof(SelectionMode),
    typeof(NavigationMenuStrip),
    SelectionMode.Single);

  public static readonly BindableProperty SizeModeProperty = BindableProperty.Create(
    nameof(SizeMode),
    typeof(NavigationMenuSizeMode),
    typeof(NavigationMenuStrip),
    NavigationMenuSizeMode.Compact,
    propertyChanged: (bindable, _, _) => ((NavigationMenuStrip)bindable).ApplySize());

  public static readonly BindableProperty ItemSpacingProperty = BindableProperty.Create(
    nameof(ItemSpacing),
    typeof(double),
    typeof(NavigationMenuStrip),
    4d,
    propertyChanged: (bindable, _, value) => ((NavigationMenuStrip)bindable).items.Spacing = (double)value);

  private readonly HorizontalStackLayout items = new() { Spacing = 4 };
  private readonly ScrollView scroll;
  private readonly Label leftChevron = Chevron(LeftChevronText, LayoutOptions.Start);
  private readonly Label rightChevron = Chevron(RightChevronText, LayoutOptions.End);
  private readonly NavigationLinkOrderWatcher orderWatcher;
  private Application? themeSource;

  public NavigationMenuStrip()
  {
    orderWatcher = new NavigationLinkOrderWatcher(Rebuild, () => Dispatcher);
    scroll = new ScrollView { Orientation = ScrollOrientation.Horizontal, HorizontalScrollBarVisibility = ScrollBarVisibility.Never, Padding = new Thickness(8, 8, 8, 4), Content = items };
    scroll.Scrolled += (_, _) => UpdateChevrons();
    scroll.SizeChanged += (_, _) => UpdateChevrons();
    items.SizeChanged += (_, _) => UpdateChevrons();
    AddTap(leftChevron, () => ScrollByPageAsync(-1));
    AddTap(rightChevron, () => ScrollByPageAsync(1));
    Content = new Grid { Children = { scroll, leftChevron, rightChevron } };
    Loaded += OnLoaded;
    Unloaded += OnUnloaded;
  }

  /// <summary>Raised on a tap of any item, after the selection changed and before the item's command runs.</summary>
  public event EventHandler<NavigationLink>? ItemTapped;

  public IEnumerable<NavigationLink>? Items
  {
    get => (IEnumerable<NavigationLink>?)GetValue(ItemsProperty);
    set => SetValue(ItemsProperty, value);
  }

  /// <summary>Links after Items, in source order, such as shortcuts. They never move by pin. A selected one is marked like the others.</summary>
  public IEnumerable<NavigationLink>? TrailingItems
  {
    get => (IEnumerable<NavigationLink>?)GetValue(TrailingItemsProperty);
    set => SetValue(TrailingItemsProperty, value);
  }

  public NavigationLink? SelectedItem
  {
    get => (NavigationLink?)GetValue(SelectedItemProperty);
    set => SetValue(SelectedItemProperty, value);
  }

  /// <summary>Single: a tap selects. None: the owner sets SelectedItem from ItemTapped.</summary>
  public SelectionMode SelectionMode
  {
    get => (SelectionMode)GetValue(SelectionModeProperty);
    set => SetValue(SelectionModeProperty, value);
  }

  /// <summary>Compact or Card. Auto and Row give Compact; a strip has no width to measure against.</summary>
  public NavigationMenuSizeMode SizeMode
  {
    get => (NavigationMenuSizeMode)GetValue(SizeModeProperty);
    set => SetValue(SizeModeProperty, value);
  }

  public double ItemSpacing
  {
    get => (double)GetValue(ItemSpacingProperty);
    set => SetValue(ItemSpacingProperty, value);
  }

  /// <summary>The item view for a link. Null when the link is not in Items.</summary>
  public NavigationMenuItem? ViewFor(NavigationLink link) => items.Children.OfType<NavigationMenuItem>().FirstOrDefault(x => ReferenceEquals(x.Link, link));

  /// <summary>Brings the item into view.</summary>
  public Task ScrollToAsync(NavigationLink link, bool animate = true) =>
    ViewFor(link) is { } item ? scroll.ScrollToAsync(item, ScrollToPosition.MakeVisible, animate) : Task.CompletedTask;

  /// <summary>Selects the item after the selected one. The last one stays.</summary>
  public void SelectNext() => SelectOffset(1);

  /// <summary>Selects the item before the selected one. The first one stays.</summary>
  public void SelectPrevious() => SelectOffset(-1);

  /// <summary>The links the strip shows: Items in pinned order, then the trailing links in source order.</summary>
  public static IReadOnlyList<NavigationLink> LinksFor(IEnumerable<NavigationLink>? items, IEnumerable<NavigationLink>? trailingItems) =>
    [.. NavigationMenuOrder.Arrange(items), .. trailingItems ?? []];

  /// <summary>The color behind an element: the nearest ancestor with an opaque solid background, up to the page. Null when none has one.</summary>
  public static Color? SurfaceColorBehind(Element? element)
  {
    for (var parent = element?.Parent; parent is not null; parent = parent.Parent)
    {
      if (parent is VisualElement { BackgroundColor: { Alpha: >= 1 } color })
      {
        return color;
      }

      if (parent is VisualElement { Background: SolidColorBrush { Color: { Alpha: >= 1 } brushColor } })
      {
        return brushColor;
      }
    }

    return null;
  }

  private static Label Chevron(string text, LayoutOptions horizontal)
  {
    var label = new Label { Text = text, FontSize = 15, HorizontalOptions = horizontal, VerticalOptions = LayoutOptions.Fill, VerticalTextAlignment = TextAlignment.Center, Padding = new Thickness(10, 6), IsVisible = false };
    label.SetDynamicResource(StyleProperty, ChevronStyleKey);
    return label;
  }

  private static void AddTap(View view, Func<Task> action)
  {
    var tap = new TapGestureRecognizer();
    tap.Tapped += async (_, _) => await action();
    view.GestureRecognizers.Add(tap);
  }

  private void SelectOffset(int offset)
  {
    var list = NavigationMenuOrder.Arrange(Items).ToList();
    if (list.Count == 0)
    {
      return;
    }

    var index = SelectedItem is null ? -1 : list.IndexOf(SelectedItem);
    var next = Math.Clamp(index + offset, 0, list.Count - 1);
    SelectedItem = list[next];
  }

  private void OnItemsChanged(IEnumerable<NavigationLink>? oldItems, IEnumerable<NavigationLink>? newItems)
  {
    if (oldItems is INotifyCollectionChanged oldNotify)
    {
      oldNotify.CollectionChanged -= OnCollectionChanged;
    }

    if (newItems is INotifyCollectionChanged newNotify)
    {
      newNotify.CollectionChanged += OnCollectionChanged;
    }

    Rebuild();
  }

  private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

  // The strip shows the links in the same pinned order as the list.
  private void Rebuild()
  {
    foreach (var item in items.Children.OfType<NavigationMenuItem>().ToList())
    {
      item.Tapped -= OnItemTapped;
      item.Link = null;
    }

    items.Clear();
    var arranged = NavigationMenuOrder.Arrange(Items);
    orderWatcher.Watch(arranged);
    foreach (var link in LinksFor(Items, TrailingItems))
    {
      var item = new NavigationMenuItem { Link = link, Size = CurrentSize() };
      item.Tapped += OnItemTapped;
      items.Add(item);
    }

    ApplySelection();
  }

  // A detached strip lets go of its links, so a long-lived view model keeps no closed page alive. A strip attached again watches them again.
  protected override void OnHandlerChanged()
  {
    base.OnHandlerChanged();
    if (Handler is null)
    {
      orderWatcher.Unwatch();
      StopWatchingTheme();
    }
    else if (!orderWatcher.IsWatching)
    {
      Rebuild();
    }
  }

  private NavigationMenuItemSize CurrentSize() => SizeMode == NavigationMenuSizeMode.Card ? NavigationMenuItemSize.Card : NavigationMenuItemSize.Compact;

  private void ApplySize()
  {
    var size = CurrentSize();
    foreach (var item in items.Children.OfType<NavigationMenuItem>())
    {
      item.Size = size;
    }
  }

  private void OnItemTapped(object? sender, NavigationLink link)
  {
    if (SelectionMode == SelectionMode.Single)
    {
      SelectedItem = link;
    }

    ItemTapped?.Invoke(this, link);
  }

  // The selected item is marked and brought into view. A trailing link is marked the same way.
  private void ApplySelection()
  {
    foreach (var link in LinksFor(Items, TrailingItems))
    {
      link.IsSelected = ReferenceEquals(link, SelectedItem);
    }

    // A hidden strip keeps a stale width, so only a visible strip scrolls here.
    var selected = items.Children.OfType<NavigationMenuItem>().FirstOrDefault(x => ReferenceEquals(x.Link, SelectedItem));
    if (selected is not null && IsVisible && scroll.Width > 0)
    {
      _ = scroll.ScrollToAsync(selected, ScrollToPosition.MakeVisible, true);
    }
  }

  private void OnLoaded(object? sender, EventArgs e)
  {
    ApplySurface();
    StopWatchingTheme();
    themeSource = Application.Current;
    if (themeSource is not null)
    {
      themeSource.RequestedThemeChanged += OnThemeChanged;
    }
  }

  private void OnUnloaded(object? sender, EventArgs e) => StopWatchingTheme();

  private void StopWatchingTheme()
  {
    if (themeSource is not null)
    {
      themeSource.RequestedThemeChanged -= OnThemeChanged;
    }

    themeSource = null;
  }

  // The page colors change in the same event, so the strip reads them one dispatch later.
  private void OnThemeChanged(object? sender, AppThemeChangedEventArgs e) => Dispatcher.Dispatch(ApplySurface);

  // The chevrons mask the items that scroll under them, so they take the color behind them, the strip's own included. The theme style color stays when nothing behind has one.
  private void ApplySurface()
  {
    foreach (var chevron in new[] { leftChevron, rightChevron })
    {
      var color = SurfaceColorBehind(chevron);
      if (color is null)
      {
        chevron.ClearValue(BackgroundColorProperty);
      }
      else
      {
        chevron.BackgroundColor = color;
      }
    }
  }

  private double ContentExtent() => items.Width + scroll.Padding.HorizontalThickness;

  private void UpdateChevrons()
  {
    var viewport = scroll.Width;
    var content = ContentExtent();
    if (viewport <= 0 || content <= 0)
    {
      leftChevron.IsVisible = rightChevron.IsVisible = false;
      return;
    }

    leftChevron.IsVisible = scroll.ScrollX > ChevronShowAt;
    rightChevron.IsVisible = content - (scroll.ScrollX + viewport) > ChevronShowAt;
  }

  private Task ScrollByPageAsync(int direction)
  {
    var maxScroll = Math.Max(0, ContentExtent() - scroll.Width);
    var target = Math.Clamp(scroll.ScrollX + direction * scroll.Width, 0, maxScroll);
    return scroll.ScrollToAsync(target, 0, false);
  }
}
