namespace CodeSoupCafe.Maui.Controls;

using System.Windows.Input;
using Microsoft.Maui.Platform;
// On iOS and Mac Catalyst, Microsoft.Maui.Platform has a native ContentView that would win over the Controls one.
using ContentView = Microsoft.Maui.Controls.ContentView;

/// <summary>Header and list until a link with content is picked. Then a strip at the top, with the content under it. A swipe goes to the next link with content.</summary>
public class NavigationMenu : ContentView
{
  public const uint TransitionLength = 250;

  public static readonly BindableProperty ItemsProperty = BindableProperty.Create(
    nameof(Items),
    typeof(IEnumerable<NavigationLink>),
    typeof(NavigationMenu),
    propertyChanged: (bindable, _, value) => ((NavigationMenu)bindable).OnItemsChanged((IEnumerable<NavigationLink>?)value));

  public static readonly BindableProperty StripTrailingItemsProperty = BindableProperty.Create(
    nameof(StripTrailingItems),
    typeof(IEnumerable<NavigationLink>),
    typeof(NavigationMenu),
    propertyChanged: (bindable, _, value) => ((NavigationMenu)bindable).strip.TrailingItems = (IEnumerable<NavigationLink>?)value);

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

  public static readonly BindableProperty BackLinkProperty = BindableProperty.Create(
    nameof(BackLink),
    typeof(NavigationLink),
    typeof(NavigationMenu),
    propertyChanged: (bindable, _, value) => ((NavigationMenu)bindable).OnBackLinkChanged((NavigationLink?)value));

  public static readonly BindableProperty AnimateTransitionsProperty = BindableProperty.Create(
    nameof(AnimateTransitions),
    typeof(bool),
    typeof(NavigationMenu),
    true);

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

  public static readonly BindableProperty CanPinProperty = BindableProperty.Create(
    nameof(CanPin),
    typeof(bool),
    typeof(NavigationMenu),
    false,
    propertyChanged: (bindable, _, value) => ((NavigationMenu)bindable).list.CanPin = (bool)value);

  public static readonly BindableProperty CanSwipeProperty = BindableProperty.Create(
    nameof(CanSwipe),
    typeof(bool),
    typeof(NavigationMenu),
    true,
    propertyChanged: (bindable, _, value) => ((NavigationMenu)bindable).collapsedLayer.IsSwipeEnabled = (bool)value);

  public static readonly BindableProperty PinCommandProperty = BindableProperty.Create(
    nameof(PinCommand),
    typeof(ICommand),
    typeof(NavigationMenu),
    propertyChanged: (bindable, _, value) => ((NavigationMenu)bindable).list.PinCommand = (ICommand?)value);

  public static readonly BindableProperty ShowsContentInPlaceProperty = BindableProperty.Create(
    nameof(ShowsContentInPlace),
    typeof(bool),
    typeof(NavigationMenu),
    true,
    propertyChanged: (bindable, _, value) => ((NavigationMenu)bindable).OnShowsContentInPlaceChanged((bool)value));

  public static readonly BindableProperty ListPaddingProperty = BindableProperty.Create(
    nameof(ListPadding),
    typeof(Thickness),
    typeof(NavigationMenu),
    default(Thickness),
    propertyChanged: (bindable, _, value) => ((NavigationMenu)bindable).list.ContentPadding = (Thickness)value);

  public static readonly BindableProperty BackCommandProperty = BindableProperty.Create(
    nameof(BackCommand),
    typeof(ICommand),
    typeof(NavigationMenu));

  // The content starts this far left of and below its place, and slots in as it fades in.
  private const double ContentSlide = 48;
  private const double ContentRise = 24;

  private readonly ContentView headerHost = new();
  private readonly NavigationMenuList list = new() { SizeMode = NavigationMenuSizeMode.Auto, SelectionMode = SelectionMode.None, VerticalOptions = LayoutOptions.Fill };
  private readonly NavigationMenuStrip strip = new() { SizeMode = NavigationMenuSizeMode.Compact, SelectionMode = SelectionMode.None };
  private readonly NavigationMenuItem backItem = new() { Size = NavigationMenuItemSize.Compact, ShowTitle = false, VerticalOptions = LayoutOptions.Center, Margin = new Thickness(8, 8, 0, 4), IsVisible = false };
  // The back item stays put; the strip scrolls beside it.
  private readonly Grid stripBar = new() { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)] };
  private readonly ContentView contentHost = new() { VerticalOptions = LayoutOptions.Fill };
  // The header and the list. It slides up and away when a link's content shows.
  private readonly Grid expandedLayer = new() { RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)] };
  // The strip bar and the content. It holds the strip too, so a drag on the strip never closes a drawer.
  private readonly TabSwipeHost collapsedLayer = new() { IsVisible = false, VerticalOptions = LayoutOptions.Fill, ClaimsDrawerDrags = true };
  // Both layers share one cell, so a change of layer never changes a row height.
  private readonly Grid root = new();
  // Copies of the items fly here between the cards and the strip, above everything and never hit by a touch.
  private readonly AbsoluteLayout overlay = new() { InputTransparent = true };
  // The popover for the content, such as an InfoButton message. It is last, so it shows above everything.
  private readonly ActionMenuOverlay actionMenu = new();
  private readonly List<NavigationMenuItem> ghosts = [];
  private readonly Dictionary<NavigationLink, NavigationMenuItem> ghostsByLink = new(ReferenceEqualityComparer.Instance);
  private readonly NavigationContentCache contentCache = new();
  // Shown in place of a content that is not built yet.
  private readonly ActivityIndicator loadingIndicator = new() { IsRunning = true, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
  private NavigationLink? shownLink;
  private int transitionVersion;
  private bool isTransitionRunning;
  private bool isPrebuildQueued;
  private bool prebuildsContent;

  public NavigationMenu()
  {
    list.ItemTapped += (_, link) => OnLinkTapped(link);
    strip.ItemTapped += (_, link) => OnLinkTapped(link);
    backItem.Tapped += (_, _) => OnBackTapped();
    collapsedLayer.SwipeLeftCommand = new Command(() => SelectedItem = NeighborWithContent(Items, SelectedItem, 1));
    collapsedLayer.SwipeRightCommand = new Command(() => SelectedItem = NeighborWithContent(Items, SelectedItem, -1));
    ExpandCommand = new Command(() => SelectedItem = null);
    stripBar.Add(backItem, 0);
    stripBar.Add(strip, 1);
    expandedLayer.Add(headerHost, 0, 0);
    expandedLayer.Add(list, 0, 1);
    collapsedLayer.Content = new Grid
    {
      RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)],
      Children = { stripBar, contentHost },
    };
    Grid.SetRow(contentHost, 1);
    root.Add(expandedLayer);
    root.Add(collapsedLayer);
    Content = new Grid { Children = { root, overlay, actionMenu } };
    ApplyCollapsed();
  }

  /// <summary>Runs on a tap on a link with content while <see cref="ShowsContentInPlace"/> is false. The app shows the content somewhere else, such as a page.</summary>
  public event EventHandler<NavigationLink>? ContentRequested;

  public IEnumerable<NavigationLink>? Items
  {
    get => (IEnumerable<NavigationLink>?)GetValue(ItemsProperty);
    set => SetValue(ItemsProperty, value);
  }

  /// <summary>Links at the end of the strip only, such as header shortcuts that the header hides while content shows. The list never shows them.</summary>
  public IEnumerable<NavigationLink>? StripTrailingItems
  {
    get => (IEnumerable<NavigationLink>?)GetValue(StripTrailingItemsProperty);
    set => SetValue(StripTrailingItemsProperty, value);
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

  /// <summary>The look of the arrow left of the strip. A tap shows the header and the full list again. Null hides it.</summary>
  public NavigationLink? BackLink
  {
    get => (NavigationLink?)GetValue(BackLinkProperty);
    set => SetValue(BackLinkProperty, value);
  }

  /// <summary>True moves the items between the cards and the strip. False swaps them at once.</summary>
  public bool AnimateTransitions
  {
    get => (bool)GetValue(AnimateTransitionsProperty);
    set => SetValue(AnimateTransitionsProperty, value);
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

  /// <summary>True shows a pin on the expanded list's Row and Card items. The strip shows no pin.</summary>
  public bool CanPin
  {
    get => (bool)GetValue(CanPinProperty);
    set => SetValue(CanPinProperty, value);
  }

  /// <summary>True shows the next or previous link on a left or right swipe across the content. Android only.</summary>
  public bool CanSwipe
  {
    get => (bool)GetValue(CanSwipeProperty);
    set => SetValue(CanSwipeProperty, value);
  }

  /// <summary>Runs on a pin tap, with the link. The app sets IsPinned and PinOrder and stores them.</summary>
  public ICommand? PinCommand
  {
    get => (ICommand?)GetValue(PinCommandProperty);
    set => SetValue(PinCommandProperty, value);
  }

  /// <summary>True shows a link's content under the strip. False keeps the list and raises <see cref="ContentRequested"/>, for a narrow screen that shows content on a page. A change to false shows the list again.</summary>
  public bool ShowsContentInPlace
  {
    get => (bool)GetValue(ShowsContentInPlaceProperty);
    set => SetValue(ShowsContentInPlaceProperty, value);
  }

  /// <summary>Space between the panel edge and the cards. The header keeps the full width.</summary>
  public Thickness ListPadding
  {
    get => (Thickness)GetValue(ListPaddingProperty);
    set => SetValue(ListPaddingProperty, value);
  }

  /// <summary>Runs on a tap on the back arrow in place of showing the list, such as on a page that shows one link's content and leaves on back. Null shows the list.</summary>
  public ICommand? BackCommand
  {
    get => (ICommand?)GetValue(BackCommandProperty);
    set => SetValue(BackCommandProperty, value);
  }

  /// <summary>Shows the header and the full list again.</summary>
  public ICommand ExpandCommand { get; }

  /// <summary>True builds the kept contents not built yet, one at a time while the main thread is idle. Set it true while the panel is open, so a tap finds a ready content.</summary>
  public bool PrebuildsContent
  {
    get => prebuildsContent;
    set
    {
      prebuildsContent = value;
      QueuePrebuild();
    }
  }

  /// <summary>What a tap on the link does. A link without content only runs its command, which the item does. A menu that cannot expand ignores a second tap.</summary>
  public static NavigationMenuTapAction ActionForTap(NavigationLink link, NavigationLink? selected, bool showsContentInPlace, bool canExpand = true)
  {
    if (!link.HasContent)
    {
      return NavigationMenuTapAction.None;
    }

    if (!showsContentInPlace)
    {
      return NavigationMenuTapAction.RequestContent;
    }

    if (!ReferenceEquals(link, selected))
    {
      return NavigationMenuTapAction.Select;
    }

    return canExpand ? NavigationMenuTapAction.Expand : NavigationMenuTapAction.None;
  }

  /// <summary>How far the header moves up while the content shows: its full height, so it leaves the top as the strip arrives.</summary>
  public static double HeaderShiftFor(double headerHeight) => -Math.Max(headerHeight, 0);

  /// <summary>The next link with content in the direction, skipping links that only run a command. The current link when there is none.</summary>
  public static NavigationLink? NeighborWithContent(IEnumerable<NavigationLink>? items, NavigationLink? current, int direction)
  {
    var links = NavigationMenuOrder.Arrange(items).ToList();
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

  /// <summary>The start offset and scale that put an item laid out at target over source, centered, keeping its shape. Anchor is the top left.</summary>
  public static (double TranslationX, double TranslationY, double Scale) MoveFrom(Rect source, Rect target)
  {
    if (target.Width <= 0 || target.Height <= 0)
    {
      return (0, 0, 1);
    }

    var scale = Math.Min(source.Width / target.Width, source.Height / target.Height);
    var x = source.X + ((source.Width - (target.Width * scale)) / 2) - target.X;
    var y = source.Y + ((source.Height - (target.Height * scale)) / 2) - target.Y;
    return (x, y, scale);
  }

  // The view's bounds in the ancestor's space, with scroll offsets taken off.
  private static Rect BoundsIn(VisualElement view, VisualElement ancestor)
  {
    double x = 0, y = 0;
    for (var current = view; current is not null && !ReferenceEquals(current, ancestor); current = current.Parent as VisualElement)
    {
      x += current.X + current.TranslationX;
      y += current.Y + current.TranslationY;
      if (current.Parent is ScrollView scroll)
      {
        x -= scroll.ScrollX;
        y -= scroll.ScrollY;
      }
    }

    return new Rect(x, y, view.Width, view.Height);
  }

  // A view never shown waits for its first size. The yield lets its siblings finish the same layout pass.
  private static async Task WhenLaidOutAsync(VisualElement view)
  {
    if (view.Width <= 0 || view.Height <= 0)
    {
      var sized = new TaskCompletionSource();
      void OnSized(object? sender, EventArgs e)
      {
        if (view.Width > 0 && view.Height > 0)
        {
          view.SizeChanged -= OnSized;
          sized.TrySetResult();
        }
      }

      view.SizeChanged += OnSized;
      await sized.Task;
    }

    await Task.Yield();
  }

  private void OnItemsChanged(IEnumerable<NavigationLink>? items)
  {
    list.Items = items;
    strip.Items = items;
    contentCache.KeepOnly(items);
    KeepGhostsOnly(items);
    QueuePrebuild();
  }

  private void OnBackLinkChanged(NavigationLink? link)
  {
    backItem.Link = link;
    backItem.IsVisible = link is not null;
  }

  private void OnLinkTapped(NavigationLink link)
  {
    // A menu with a BackCommand leaves on back, so it never shows its list.
    switch (ActionForTap(link, SelectedItem, ShowsContentInPlace, canExpand: BackCommand is null))
    {
      case NavigationMenuTapAction.Select:
        SelectedItem = link;
        break;
      case NavigationMenuTapAction.Expand:
        SelectedItem = null;
        break;
      case NavigationMenuTapAction.RequestContent:
        ContentRequested?.Invoke(this, link);
        break;
    }
  }

  private void OnBackTapped()
  {
    if (BackCommand is not { } back)
    {
      SelectedItem = null;
      return;
    }

    if (back.CanExecute(null))
    {
      back.Execute(null);
    }
  }

  private void OnShowsContentInPlaceChanged(bool showsContentInPlace)
  {
    if (!showsContentInPlace)
    {
      SelectedItem = null;
    }

    QueuePrebuild();
  }

  // A prebuild asked for before the menu is on screen starts here.
  protected override void OnHandlerChanged()
  {
    base.OnHandlerChanged();
    QueuePrebuild();
  }

  // A change between the cards and the strip moves the items. A change inside the strip only swaps the content.
  private void OnSelectedItemChanged(NavigationLink? selected)
  {
    var collapse = selected?.HasContent == true;
    var moves = collapse != IsCollapsed && AnimateTransitions && Width > 0;
    var sources = moves ? ItemBounds(onStrip: IsCollapsed) : [];
    StopTransition();
    // The strip is still hidden here, so it does not start its own scroll.
    strip.SelectedItem = selected;
    if (!moves)
    {
      IsCollapsed = collapse;
      ApplyCollapsed();
      ShowContent();
      QueuePrebuild();
      return;
    }

    var headerShift = HeaderShiftFor(headerHost.Height);
    list.Opacity = 0;
    stripBar.Opacity = 0;
    if (collapse)
    {
      contentHost.Opacity = 0;
    }
    else
    {
      headerHost.Opacity = 0;
      headerHost.TranslationY = headerShift;
    }

    IsCollapsed = collapse;
    // Both layers show during the move: the leaving one animates out over the arriving one.
    expandedLayer.IsVisible = true;
    collapsedLayer.IsVisible = true;
    isTransitionRunning = true;
    _ = MoveItemsAsync(sources, collapse, headerShift);
  }

  // The selected link's content shows under the strip. A kept view shows at once. A view not built yet shows the indicator first.
  private void ShowContent()
  {
    var link = IsCollapsed ? SelectedItem : null;
    if (!ReferenceEquals(link, shownLink))
    {
      shownLink = link;
      contentHost.Content = link is null ? null : contentCache.KeptViewFor(link) ?? loadingIndicator;
    }

    QueueContentBuild();
  }

  // The build waits for the end of a move and for one drawn frame, so the indicator shows and no move stalls.
  private void QueueContentBuild()
  {
    if (shownLink is { } link && ReferenceEquals(contentHost.Content, loadingIndicator) && !isTransitionRunning)
    {
      MainThreadPacing.AfterNextFrame(Dispatcher, () => BuildShownContent(link));
    }
  }

  // A tap on another link, or a new move, while this one waited leaves it unbuilt.
  private void BuildShownContent(NavigationLink link)
  {
    if (!ReferenceEquals(link, shownLink) || !ReferenceEquals(contentHost.Content, loadingIndicator) || isTransitionRunning)
    {
      return;
    }

    contentHost.Content = contentCache.ViewFor(link);
    QueuePrebuild();
  }

  private void QueuePrebuild()
  {
    if (isPrebuildQueued || !CanPrebuild())
    {
      return;
    }

    isPrebuildQueued = true;
    MainThreadPacing.WhenIdle(Dispatcher, PrebuildNext);
  }

  private bool CanPrebuild() =>
    prebuildsContent && ShowsContentInPlace && !isTransitionRunning && Handler is not null && NextPrebuildStep() is not null;

  // In order: a card copy for each move, then per content its views and then its platform views, so a tap only shows what is ready.
  private Action? NextPrebuildStep()
  {
    if (NavigationMenuOrder.Arrange(Items).FirstOrDefault(link => !ghostsByLink.ContainsKey(link)) is { } ghostLink)
    {
      return () => _ = GhostFor(ghostLink);
    }

    // The content host's context, so the content keeps these platform views when it shows there.
    if (contentHost.Handler?.MauiContext is { } contentContext && contentCache.NextWithoutPlatformView(Items) is { } builtView)
    {
      return () => _ = builtView.ToHandler(contentContext);
    }

    return contentCache.NextToBuild(Items) is { } link ? () => BuildKeptContent(link) : null;
  }

  private void BuildKeptContent(NavigationLink link)
  {
    var view = contentCache.ViewFor(link);
    if (ReferenceEquals(link, shownLink) && ReferenceEquals(contentHost.Content, loadingIndicator))
    {
      contentHost.Content = view;
    }
  }

  // One step per idle moment. The next one waits for a drawn frame and a new idle moment, so input runs between steps.
  private void PrebuildNext()
  {
    isPrebuildQueued = false;
    if (!CanPrebuild() || NextPrebuildStep() is not { } step)
    {
      return;
    }

    step();
    MainThreadPacing.AfterNextFrame(Dispatcher, QueuePrebuild);
  }

  // Only items in view fly. An item scrolled out of view just shows at the end.
  private Dictionary<NavigationLink, Rect> ItemBounds(bool onStrip)
  {
    var bounds = new Dictionary<NavigationLink, Rect>();
    var visible = new Rect(0, 0, root.Width, root.Height);
    foreach (var link in Items ?? [])
    {
      if (ItemView(link, onStrip) is { Width: > 0, Height: > 0 } item && BoundsIn(item, root) is var itemBounds && itemBounds.IntersectsWith(visible))
      {
        bounds[link] = itemBounds;
      }
    }

    return bounds;
  }

  private NavigationMenuItem? ItemView(NavigationLink link, bool onStrip) => onStrip ? strip.ViewFor(link) : list.ViewFor(link);

  // The finally shows the real items again, so a failed move never leaves them hidden.
  private async Task MoveItemsAsync(Dictionary<NavigationLink, Rect> sources, bool toStrip, double headerShift)
  {
    var version = ++transitionVersion;
    try
    {
      if (await FlyItemsAsync(sources, toStrip, version, headerShift) && toStrip)
      {
        await RevealContentAsync(version);
      }
    }
    finally
    {
      if (version == transitionVersion)
      {
        EndTransition();
      }
    }
  }

  // A kept content slides in. A content not built yet shows the indicator and is built after the move, so a first build never stalls it.
  private async Task RevealContentAsync(int version)
  {
    if (version != transitionVersion)
    {
      return;
    }

    ApplyCollapsed();
    contentHost.TranslationX = -ContentSlide;
    contentHost.TranslationY = ContentRise;
    ShowContent();
    await Task.WhenAll(
      contentHost.FadeToAsync(1, TransitionLength, Easing.CubicOut),
      contentHost.TranslateToAsync(0, 0, TransitionLength, Easing.CubicOut));
  }

  // Each item flies from its old place to its new place. Copies fly. The header moves with the list. False when a newer change took over.
  private async Task<bool> FlyItemsAsync(Dictionary<NavigationLink, Rect> sources, bool toStrip, int version, double headerShift)
  {
    var targets = sources.Keys.Select(link => (Link: link, View: ItemView(link, toStrip))).Where(x => x.View is not null).ToList();
    if (targets.Count > 0)
    {
      await WhenLaidOutAsync(targets[0].View!);
    }

    if (toStrip && SelectedItem is { } selected)
    {
      await strip.ScrollToAsync(selected, false);
    }

    if (version != transitionVersion)
    {
      return false;
    }

    var flights = new List<Task>();
    foreach (var (link, _) in targets)
    {
      // A pin change during the waits rebuilds the items, so each view is looked up again.
      if (ItemView(link, toStrip) is not { Width: > 0, Height: > 0 } target)
      {
        continue;
      }

      var to = BoundsIn(target, root);
      var (translationX, translationY, scale) = MoveFrom(sources[link], to);
      var ghost = GhostFor(link);
      ghost.Size = target.Size;
      ghost.CardSide = target.CardSide;
      ghost.ShowTitle = target.ShowTitle;
      ghost.CanPin = target.CanPin;
      ghost.TranslationX = translationX;
      ghost.TranslationY = translationY;
      ghost.Scale = scale;
      AbsoluteLayout.SetLayoutBounds(ghost, to);
      ghost.IsVisible = true;
      ghosts.Add(ghost);
      flights.Add(ghost.TranslateToAsync(0, 0, TransitionLength, Easing.CubicOut));
      flights.Add(ghost.ScaleToAsync(1, TransitionLength, Easing.CubicOut));
    }

    // To the strip, the header slides up and away. To the list, it slides back down and the content fades out.
    flights.Add(headerHost.TranslateToAsync(0, toStrip ? headerShift : 0, TransitionLength, Easing.CubicOut));
    flights.Add(headerHost.FadeToAsync(toStrip ? 0 : 1, TransitionLength, Easing.CubicOut));
    if (!toStrip)
    {
      flights.Add(contentHost.FadeToAsync(0, TransitionLength, Easing.CubicOut));
    }

    await Task.WhenAll(flights);
    if (version != transitionVersion)
    {
      return false;
    }

    LandItems();
    return true;
  }

  // The copies hide for the next move and the real items show in their place.
  private void LandItems()
  {
    foreach (var ghost in ghosts)
    {
      ghost.CancelAnimations();
      ghost.IsVisible = false;
    }

    ghosts.Clear();
    stripBar.Opacity = 1;
    list.Opacity = 1;
  }

  // One copy per link, kept hidden above the menu, so a move never builds a card.
  private NavigationMenuItem GhostFor(NavigationLink link)
  {
    if (ghostsByLink.TryGetValue(link, out var ghost))
    {
      return ghost;
    }

    ghost = new NavigationMenuItem { Link = link, AnchorX = 0, AnchorY = 0, IsVisible = false };
    ghostsByLink[link] = ghost;
    overlay.Add(ghost);
    return ghost;
  }

  // A link that left the menu drops its copy, and the copy lets go of the link.
  private void KeepGhostsOnly(IEnumerable<NavigationLink>? items)
  {
    var current = new HashSet<NavigationLink>(items ?? [], ReferenceEqualityComparer.Instance);
    foreach (var (link, ghost) in ghostsByLink.Where(entry => !current.Contains(entry.Key)).ToList())
    {
      ghost.CancelAnimations();
      ghost.Link = null;
      _ = overlay.Remove(ghost);
      _ = ghostsByLink.Remove(link);
    }
  }

  // Ends a move at once. A new change calls it first, so a tap during a move leaves no copy.
  private void StopTransition()
  {
    transitionVersion++;
    isTransitionRunning = false;
    LandItems();
    foreach (var view in new View[] { headerHost, contentHost })
    {
      view.CancelAnimations();
      view.Opacity = 1;
      view.TranslationX = 0;
      view.TranslationY = 0;
    }
  }

  // Ends a move and leaves only the current layer, with its content.
  private void EndTransition()
  {
    StopTransition();
    ApplyCollapsed();
    ShowContent();
    QueuePrebuild();
  }

  // The strip itself is hidden too, so its own IsVisible check stops a scroll while hidden.
  private void ApplyCollapsed()
  {
    var collapsed = IsCollapsed;
    expandedLayer.IsVisible = !collapsed;
    collapsedLayer.IsVisible = collapsed;
    strip.IsVisible = collapsed;
  }
}
