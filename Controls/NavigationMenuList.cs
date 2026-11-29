namespace CodeSoupCafe.Maui.Controls;

using System.Collections.Specialized;
using System.Windows.Input;
using Microsoft.Maui.Layouts;

/// <summary>A vertical list of NavigationMenuItem. In Auto mode it picks Compact, Row, or Card from its own measured width. Cards wrap; the other sizes stack.</summary>
public class NavigationMenuList : ContentView
{
  public static readonly BindableProperty ItemsProperty = BindableProperty.Create(
    nameof(Items),
    typeof(IEnumerable<NavigationLink>),
    typeof(NavigationMenuList),
    propertyChanged: (bindable, oldValue, newValue) => ((NavigationMenuList)bindable).OnItemsChanged(oldValue as IEnumerable<NavigationLink>, newValue as IEnumerable<NavigationLink>));

  public static readonly BindableProperty SelectedItemProperty = BindableProperty.Create(
    nameof(SelectedItem),
    typeof(NavigationLink),
    typeof(NavigationMenuList),
    defaultBindingMode: BindingMode.TwoWay,
    propertyChanged: (bindable, _, _) => ((NavigationMenuList)bindable).ApplySelection());

  public static readonly BindableProperty SelectionModeProperty = BindableProperty.Create(
    nameof(SelectionMode),
    typeof(SelectionMode),
    typeof(NavigationMenuList),
    SelectionMode.Single);

  public static readonly BindableProperty SizeModeProperty = BindableProperty.Create(
    nameof(SizeMode),
    typeof(NavigationMenuSizeMode),
    typeof(NavigationMenuList),
    NavigationMenuSizeMode.Auto,
    propertyChanged: (bindable, _, _) => ((NavigationMenuList)bindable).ApplySize());

  public static readonly BindableProperty ShowTitlesProperty = BindableProperty.Create(
    nameof(ShowTitles),
    typeof(bool),
    typeof(NavigationMenuList),
    true,
    propertyChanged: (bindable, _, value) => ((NavigationMenuList)bindable).ForEachItem(item => item.ShowTitle = (bool)value));

  public static readonly BindableProperty CompactMaxWidthProperty = BindableProperty.Create(
    nameof(CompactMaxWidth),
    typeof(double),
    typeof(NavigationMenuList),
    NavigationMenuSizing.DefaultCompactMaxWidth,
    propertyChanged: (bindable, _, _) => ((NavigationMenuList)bindable).ApplySize());

  public static readonly BindableProperty CardMinWidthProperty = BindableProperty.Create(
    nameof(CardMinWidth),
    typeof(double),
    typeof(NavigationMenuList),
    NavigationMenuSizing.DefaultCardMinWidth,
    propertyChanged: (bindable, _, _) => ((NavigationMenuList)bindable).ApplySize());

  public static readonly BindableProperty ItemSpacingProperty = BindableProperty.Create(
    nameof(ItemSpacing),
    typeof(double),
    typeof(NavigationMenuList),
    4d,
    propertyChanged: (bindable, _, _) => ((NavigationMenuList)bindable).ApplySize());

  public static readonly BindableProperty ItemStyleKeyProperty = BindableProperty.Create(
    nameof(ItemStyleKey),
    typeof(string),
    typeof(NavigationMenuList),
    NavigationMenuItem.StyleKey,
    propertyChanged: (bindable, _, value) => ((NavigationMenuList)bindable).ForEachItem(item => item.ItemStyleKey = (string)value));

  public static readonly BindableProperty CanPinProperty = BindableProperty.Create(
    nameof(CanPin),
    typeof(bool),
    typeof(NavigationMenuList),
    false,
    propertyChanged: (bindable, _, value) => ((NavigationMenuList)bindable).ForEachItem(item => item.CanPin = (bool)value));

  public static readonly BindableProperty PinCommandProperty = BindableProperty.Create(
    nameof(PinCommand),
    typeof(ICommand),
    typeof(NavigationMenuList),
    propertyChanged: (bindable, _, value) => ((NavigationMenuList)bindable).ForEachItem(item => item.PinCommand = (ICommand?)value));

  public static readonly BindableProperty ContentPaddingProperty = BindableProperty.Create(
    nameof(ContentPadding),
    typeof(Thickness),
    typeof(NavigationMenuList),
    default(Thickness),
    propertyChanged: (bindable, _, value) => ((NavigationMenuList)bindable).OnContentPaddingChanged((Thickness)value));

  private readonly ScrollView scroll;
  private readonly List<NavigationMenuItem> items = [];
  private readonly NavigationLinkOrderWatcher orderWatcher;
  private Layout layout;
  private NavigationMenuItemSize currentSize = NavigationMenuItemSize.Row;
  private double measuredWidth = -1;

  public NavigationMenuList()
  {
    orderWatcher = new NavigationLinkOrderWatcher(Rebuild, () => Dispatcher);
    layout = CreateLayout(isCard: false);
    scroll = new ScrollView { Orientation = ScrollOrientation.Vertical, VerticalScrollBarVisibility = ScrollBarVisibility.Never, Content = layout };
    Content = scroll;
  }

  /// <summary>Raised on a tap of any item, after the selection changed and before the item's command runs.</summary>
  public event EventHandler<NavigationLink>? ItemTapped;

  public IEnumerable<NavigationLink>? Items
  {
    get => (IEnumerable<NavigationLink>?)GetValue(ItemsProperty);
    set => SetValue(ItemsProperty, value);
  }

  public NavigationLink? SelectedItem
  {
    get => (NavigationLink?)GetValue(SelectedItemProperty);
    set => SetValue(SelectedItemProperty, value);
  }

  /// <summary>Single: a tap selects and marks the link. None: the app drives Link.IsSelected itself, as a tool bar does.</summary>
  public SelectionMode SelectionMode
  {
    get => (SelectionMode)GetValue(SelectionModeProperty);
    set => SetValue(SelectionModeProperty, value);
  }

  public NavigationMenuSizeMode SizeMode
  {
    get => (NavigationMenuSizeMode)GetValue(SizeModeProperty);
    set => SetValue(SizeModeProperty, value);
  }

  public bool ShowTitles
  {
    get => (bool)GetValue(ShowTitlesProperty);
    set => SetValue(ShowTitlesProperty, value);
  }

  public double CompactMaxWidth
  {
    get => (double)GetValue(CompactMaxWidthProperty);
    set => SetValue(CompactMaxWidthProperty, value);
  }

  public double CardMinWidth
  {
    get => (double)GetValue(CardMinWidthProperty);
    set => SetValue(CardMinWidthProperty, value);
  }

  public double ItemSpacing
  {
    get => (double)GetValue(ItemSpacingProperty);
    set => SetValue(ItemSpacingProperty, value);
  }

  /// <summary>The style key of an unselected item, passed to every item.</summary>
  public string ItemStyleKey
  {
    get => (string)GetValue(ItemStyleKeyProperty);
    set => SetValue(ItemStyleKeyProperty, value);
  }

  /// <summary>True shows a pin on Row and Card items. A tap on it runs PinCommand with the link.</summary>
  public bool CanPin
  {
    get => (bool)GetValue(CanPinProperty);
    set => SetValue(CanPinProperty, value);
  }

  /// <summary>Runs on a pin tap, with the link. The app sets IsPinned and PinOrder; the list then moves the item.</summary>
  public ICommand? PinCommand
  {
    get => (ICommand?)GetValue(PinCommandProperty);
    set => SetValue(PinCommandProperty, value);
  }

  /// <summary>Space between the list edge and the items, inside the scroll. The cards size to the width left over.</summary>
  public Thickness ContentPadding
  {
    get => (Thickness)GetValue(ContentPaddingProperty);
    set => SetValue(ContentPaddingProperty, value);
  }

  /// <summary>The size the items use now.</summary>
  public NavigationMenuItemSize CurrentSize => currentSize;

  /// <summary>The item view for a link, for example as a popover anchor. Null when the link is not in Items.</summary>
  public NavigationMenuItem? ViewFor(NavigationLink link) => items.FirstOrDefault(x => ReferenceEquals(x.Link, link));

  /// <summary>Brings the item into view.</summary>
  public Task ScrollToAsync(NavigationLink link, bool animate = true) =>
    ViewFor(link) is { } item ? scroll.ScrollToAsync(item, ScrollToPosition.MakeVisible, animate) : Task.CompletedTask;

  // Only a new width can change the size, so a layout pass with the same width does nothing.
  protected override void OnSizeAllocated(double width, double height)
  {
    base.OnSizeAllocated(width, height);
    if (width == measuredWidth)
    {
      return;
    }

    measuredWidth = width;
    ApplySize();
  }

  // The inner scroll follows the list's own options, so a Start list measures to its rows and a Fill list fills.
  protected override void OnPropertyChanged(string? propertyName = null)
  {
    base.OnPropertyChanged(propertyName);
    if (propertyName == HorizontalOptionsProperty.PropertyName)
    {
      scroll.HorizontalOptions = HorizontalOptions;
    }
    else if (propertyName == VerticalOptionsProperty.PropertyName)
    {
      scroll.VerticalOptions = VerticalOptions;
    }
  }

  private Layout CreateLayout(bool isCard) => isCard
    ? new FlexLayout { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap, JustifyContent = FlexJustify.Start, AlignItems = FlexAlignItems.Start, AlignContent = FlexAlignContent.Start, Padding = ContentPadding }
    : new VerticalStackLayout { Padding = ContentPadding };

  private void OnContentPaddingChanged(Thickness padding)
  {
    layout.Padding = padding;
    ApplySize();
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

  // The item views are rebuilt from the links in pinned order; a rebuild is cheap, the list is short.
  private void Rebuild()
  {
    foreach (var item in items)
    {
      item.Tapped -= OnItemTapped;
      item.Link = null;
    }

    items.Clear();
    layout.Clear();
    var arranged = NavigationMenuOrder.Arrange(Items);
    orderWatcher.Watch(arranged);
    foreach (var link in arranged)
    {
      var item = new NavigationMenuItem { Link = link, CardSide = CurrentCardSide(), Size = currentSize, ShowTitle = ShowTitles, CanPin = CanPin, PinCommand = PinCommand, ItemStyleKey = ItemStyleKey, Margin = new Thickness(ItemSpacing / 2) };
      item.Tapped += OnItemTapped;
      items.Add(item);
      layout.Add(item);
    }

    ApplySelection();
  }

  // A detached list lets go of its links, so a long-lived view model keeps no closed page alive. A list attached again watches them again.
  protected override void OnHandlerChanged()
  {
    base.OnHandlerChanged();
    if (Handler is null)
    {
      orderWatcher.Unwatch();
    }
    else if (!orderWatcher.IsWatching)
    {
      Rebuild();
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

  private void ApplySelection()
  {
    if (SelectionMode != SelectionMode.Single)
    {
      return;
    }

    foreach (var link in Items ?? [])
    {
      link.IsSelected = ReferenceEquals(link, SelectedItem);
    }
  }

  // Cards wrap in a FlexLayout; Compact and Row stack. A change of kind swaps the layout and moves the items over.
  private void ApplySize()
  {
    var size = NavigationMenuSizing.Resolve(SizeMode, Width, CompactMaxWidth, CardMinWidth);
    var isCard = size == NavigationMenuItemSize.Card;
    var cardSide = CurrentCardSide();
    if (size == currentSize && isCard == layout is FlexLayout && items.All(item => item.Size == size && item.CardSide == cardSide && item.Margin.Left == ItemSpacing / 2))
    {
      return;
    }

    currentSize = size;
    if (isCard != layout is FlexLayout)
    {
      layout.Clear();
      layout = CreateLayout(isCard);
      foreach (var item in items)
      {
        layout.Add(item);
      }

      scroll.Content = layout;
    }

    ForEachItem(item =>
    {
      item.CardSide = cardSide;
      item.Size = currentSize;
      item.Margin = new Thickness(ItemSpacing / 2);
    });
  }

  private double CurrentCardSide() => NavigationMenuSizing.CardSideFor(Width - ContentPadding.HorizontalThickness, ItemSpacing);

  private void ForEachItem(Action<NavigationMenuItem> action)
  {
    foreach (var item in items)
    {
      action(item);
    }
  }
}
