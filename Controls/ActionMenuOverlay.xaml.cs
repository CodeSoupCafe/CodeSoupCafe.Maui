namespace CodeSoupCafe.Maui.Controls;

using CodeSoupCafe.Maui.Graphics;
using CodeSoupCafe.Maui.Models;
using Microsoft.Maui.Layouts;

/// <summary>The one popover menu a page uses. Place it last in a root grid, spanning every row. Its rows are NavigationMenuItem in Row size, or OpenMessage shows a short text instead. A tap or a drag outside the menu, or leaving the page, closes it. After a rotation or a resize it moves back to its anchor. While closed, the menu stays in the layout, hidden and input-transparent, so it is placed from its laid-out size in the pass that sizes it.</summary>
public partial class ActionMenuOverlay : Grid
{
  // Sizes within half a unit are the same size.
  private const double SizeTolerance = 0.5;
  public const string BackRowAutomationId = "ActionMenu.Back";
  public const string BubbleAutomationId = "ActionMenu.Bubble";

  public static readonly BindableProperty ItemsProperty = BindableProperty.Create(
    nameof(Items),
    typeof(IReadOnlyList<NavigationLink>),
    typeof(ActionMenuOverlay),
    propertyChanged: (bindable, _, value) => ((ActionMenuOverlay)bindable).rows.Items = (IReadOnlyList<NavigationLink>?)value);

  private Page? hostPage;
  private VisualElement? observedRoot;
  private WeakReference<VisualElement>? anchorReference;
  private object? anchorBindingContext;
  private MenuPlacement placement;
  private Point positionInAnchor;
  private bool isOpen;
  // The rows of each menu above the open sub-menu, nearest last.
  private readonly Stack<IReadOnlyList<NavigationLink>> parentMenus = new();
  private readonly Command backCommand;
  // The scroll views and lists around the anchor; a scroll moves the open menu with the anchor.
  private readonly List<VisualElement> watchedScrollers = [];
  // Android draws a view's shadow also at opacity 0, so the hidden menu has a shadow that draws nothing.
  private readonly Shadow concealedShadow = new() { Opacity = 0 };
  private Action? bubbleTapped;

  public ActionMenuOverlay()
  {
    backCommand = new Command(ShowParentMenu);
    InitializeComponent();
    ConcealMenu();
    Loaded += OnLoaded;
    Unloaded += OnUnloaded;
  }

  public IReadOnlyList<NavigationLink>? Items
  {
    get => (IReadOnlyList<NavigationLink>?)GetValue(ItemsProperty);
    set => SetValue(ItemsProperty, value);
  }

  /// <summary>What the open menu is about, such as a card or a message. Null while closed.</summary>
  public object? Context { get; private set; }

  public bool IsOpen => isOpen;

  /// <summary>Raised once per close, with the context the menu was open for.</summary>
  public event EventHandler<ActionMenuClosedEventArgs>? Closed;

  /// <summary>Raised before a backdrop tap closes the menu. A page can treat that tap as the first tap of a gesture.</summary>
  public event EventHandler<ActionMenuBackdropTappedEventArgs>? BackdropTapped;

  /// <summary>The page's overlay for an element: the last one in the nearest layout up the tree. It also finds one from inside a component.</summary>
  public static ActionMenuOverlay? FindFor(Element element)
  {
    ArgumentNullException.ThrowIfNull(element);
    for (var current = element.Parent; current is not null; current = current.Parent)
    {
      if (current is Layout layout && layout.Children.OfType<ActionMenuOverlay>().LastOrDefault() is { } overlay)
      {
        return overlay;
      }
    }

    return null;
  }

  /// <summary>Opens at the finger, below and to the right of the tap, flipped above where the screen ends. Without a tap position it anchors to the view.</summary>
  public void Open(TappedEventArgs tap, VisualElement anchor, IReadOnlyList<NavigationLink> items, object? context = null)
  {
    ArgumentNullException.ThrowIfNull(tap);
    ArgumentNullException.ThrowIfNull(anchor);
    if (tap.GetPosition(Root) is not Point touchInRoot)
    {
      Open(anchor, items, context);
      return;
    }

    var anchorInRoot = AnchorBoundsInRoot(anchor);
    var pointInAnchor = new Point(touchInRoot.X - anchorInRoot.X, touchInRoot.Y - anchorInRoot.Y);
    Show(anchor, MenuPlacement.TouchPoint, pointInAnchor, items, context, showsBackdrop: true);
  }

  /// <summary>Opens at a position that the anchor reports in its own units, such as under the start of a text selection. There is no backdrop: the page still scrolls, and the native selection closes the menu when it ends.</summary>
  public void Open(Point positionInAnchor, VisualElement anchor, IReadOnlyList<NavigationLink> items, object? context = null)
  {
    ArgumentNullException.ThrowIfNull(anchor);
    Show(anchor, MenuPlacement.TouchPoint, positionInAnchor, items, context, showsBackdrop: false);
  }

  /// <summary>Opens beside the anchor, top edges lined up: right of it, or left of it at the right edge. It slides up at the bottom edge. For a button, which has no tap position.</summary>
  public void Open(VisualElement anchor, IReadOnlyList<NavigationLink> items, object? context = null)
  {
    ArgumentNullException.ThrowIfNull(anchor);
    Show(anchor, MenuPlacement.AnchorEdge, Point.Zero, items, context, showsBackdrop: true);
  }

  /// <summary>Opens a short text in place of the rows, beside the anchor like a button menu. For an info button.</summary>
  public void OpenMessage(VisualElement anchor, string text, object? context = null)
  {
    ArgumentNullException.ThrowIfNull(anchor);
    ArgumentException.ThrowIfNullOrWhiteSpace(text);
    SetMessage(text, context);
    ShowBackdrop(true);
    Anchor(anchor, MenuPlacement.AnchorEdge, Point.Zero);
  }

  /// <summary>Opens a small "more" bubble at a position in the anchor's units, such as at the end of a kept text selection. A tap runs the action, which opens the owner's menu again. There is no backdrop, as for a selection menu.</summary>
  public void OpenBubble(Point positionInAnchor, VisualElement anchor, Action tapped, object? context = null)
  {
    ArgumentNullException.ThrowIfNull(anchor);
    ArgumentNullException.ThrowIfNull(tapped);
    CloseOtherContext(context);
    parentMenus.Clear();
    // The rows stay set but hidden: a row tap can open the bubble, and the close clears the rows only after the tap has run.
    rows.IsVisible = false;
    messageScroll.IsVisible = false;
    bubble.IsVisible = true;
    bubbleTapped = tapped;
    Context = context;
    ShowBackdrop(false);
    Anchor(anchor, MenuPlacement.TouchPoint, positionInAnchor);
  }

  /// <summary>Moves the open menu to a new position in its anchor's units. It stays shown and keeps its rows.</summary>
  public void MoveTo(Point positionInAnchor)
  {
    if (!isOpen)
    {
      return;
    }

    this.positionInAnchor = positionInAnchor;
    Place();
  }

  public void Close() => Close(null);

  // The grid arranges the menu first, so the placement reads the menu's laid-out size in the same pass.
  protected override ILayoutManager CreateLayoutManager() => new PlacingLayoutManager(base.CreateLayoutManager(), Place);

  private void Close(NavigationLink? ranItem)
  {
    if (!isOpen)
    {
      return;
    }

    isOpen = false;
    parentMenus.Clear();
    HideMenu();
    StopWatchingRoot();
    StopWatchingScrolls();
    anchorReference = null;
    anchorBindingContext = null;
    var context = Context;
    Context = null;
    Dispatcher.Dispatch(ClearContentWhileClosed);
    Closed?.Invoke(this, new ActionMenuClosedEventArgs(context, ranItem));
  }

  // The parent grid the overlay fills.
  private VisualElement Root => Parent as VisualElement ?? this;

  // Keeps what the menu was opened with, so a resize can run the same placement again.
  private void Show(VisualElement anchor, MenuPlacement menuPlacement, Point pointInAnchor, IReadOnlyList<NavigationLink> items, object? context, bool showsBackdrop)
  {
    SetMenu(items, context);
    ShowBackdrop(showsBackdrop);
    Anchor(anchor, menuPlacement, pointInAnchor);
  }

  // Without the backdrop, only the menu takes touches; the rest reach the page behind.
  private void ShowBackdrop(bool shows)
  {
    backdrop.IsVisible = shows;
    InputTransparent = !shows;
  }

  // The menu stays hidden until the next layout pass sizes and places it, so it never shows at a wrong place or empty.
  private void Anchor(VisualElement anchor, MenuPlacement menuPlacement, Point pointInAnchor)
  {
    anchorReference = new WeakReference<VisualElement>(anchor);
    anchorBindingContext = anchor.BindingContext;
    placement = menuPlacement;
    positionInAnchor = pointInAnchor;
    isOpen = true;
    ConcealMenu();
    menu.InputTransparent = false;
    menu.MaximumHeightRequest = double.PositiveInfinity;
    WatchRoot();
    WatchScrolls(anchor);
    InvalidateMeasure();
  }

  private void ConcealMenu()
  {
    menu.Opacity = 0;
    menu.Shadow = concealedShadow;
  }

  // Without the local value, the shadow of the menu's style shows again.
  private void RevealMenu()
  {
    menu.ClearValue(ShadowProperty);
    menu.Opacity = 1;
  }

  // Hidden and input-transparent, but still laid out, so the next open has real sizes at once.
  private void HideMenu()
  {
    ConcealMenu();
    menu.InputTransparent = true;
    ShowBackdrop(false);
  }

  // The closed menu lets go of its rows and text, so a screen reader finds nothing. A row's tap has run by then.
  private void ClearContentWhileClosed()
  {
    if (isOpen)
    {
      return;
    }

    Items = [];
    message.Text = null;
    HideBubble();
  }

  // Menus on one page share the overlay, so a menu for another context first closes the open one and its owner hears it.
  private void SetMenu(IReadOnlyList<NavigationLink> items, object? context)
  {
    ArgumentNullException.ThrowIfNull(items);
    CloseOtherContext(context);
    parentMenus.Clear();
    Items = items;
    messageScroll.IsVisible = false;
    HideBubble();
    rows.IsVisible = true;
    Context = context;
  }

  // The text width follows the menu style, so it measures wrapped.
  private void SetMessage(string text, object? context)
  {
    CloseOtherContext(context);
    Items = [];
    message.Text = text;
    message.MaximumWidthRequest = menu.MaximumWidthRequest - menu.Padding.HorizontalThickness - menu.StrokeThickness * 2;
    rows.IsVisible = false;
    HideBubble();
    messageScroll.IsVisible = true;
    Context = context;
  }

  private void HideBubble()
  {
    bubble.IsVisible = false;
    bubbleTapped = null;
  }

  // The bubble's owner opens its menu again; the overlay stays open for it, so no close runs between.
  private void OnBubbleClicked(object? sender, EventArgs e) => bubbleTapped?.Invoke();

  private void CloseOtherContext(object? context)
  {
    if (isOpen && !Equals(Context, context))
    {
      Close();
    }
  }

  // The one placement path. It runs after each arrange while open and after a resize, from the menu's laid-out size.
  private void Place()
  {
    if (!isOpen
      || menu.Width <= 0
      || menu.Height <= 0
      || Root.Width <= 0
      || Root.Height <= 0
      || anchorReference is null
      || !anchorReference.TryGetTarget(out var anchor)
      || !HeightCapApplied())
    {
      return;
    }

    var menuSize = new Size(menu.Width, menu.Height);
    var rootSize = new Size(Root.Width, Root.Height);
    var anchorInRoot = AnchorBoundsInRoot(anchor);
    var topLeft = placement == MenuPlacement.TouchPoint
      ? MenuPlacementCalculator.AtTouch(new Point(anchorInRoot.X + positionInAnchor.X, anchorInRoot.Y + positionInAnchor.Y), menuSize, rootSize)
      : MenuPlacementCalculator.BesideAnchor(anchorInRoot, menuSize, rootSize);

    // A translation moves the menu without another layout pass.
    menu.TranslationX = topLeft.X;
    menu.TranslationY = topLeft.Y;
    RevealMenu();
  }

  // A long list stops at MaxVisibleRows and scrolls. A new cap takes one more layout pass; a menu taller than its cap waits hidden for it.
  private bool HeightCapApplied()
  {
    var cap = HeightCap();
    var tooTall = menu.Height > cap + SizeTolerance;
    var capChanges = Math.Abs(menu.MaximumHeightRequest - cap) > SizeTolerance;
    if (!capChanges || (!tooTall && menu.MaximumHeightRequest > cap))
    {
      return true;
    }

    Dispatcher.Dispatch(() =>
    {
      if (isOpen)
      {
        menu.MaximumHeightRequest = cap;
      }
    });
    return !tooTall;
  }

  // Rows use the sizes this layout pass measured. A message has no rows, so only the root height caps it.
  private double HeightCap()
  {
    var chromeHeight = menu.Padding.VerticalThickness + menu.StrokeThickness * 2;
    var rowViews = rows.IsVisible ? (Items ?? []).Select(rows.ViewFor).OfType<NavigationMenuItem>().ToList() : [];
    var fullHeight = rowViews.Count > 0 ? rowViews.Sum(row => row.DesiredSize.Height) + chromeHeight : double.PositiveInfinity;
    return MenuPlacementCalculator.CappedHeight(fullHeight, rowViews.Count, chromeHeight, Root.Height);
  }

  private Rect AnchorBoundsInRoot(VisualElement anchor)
  {
    var anchorPosition = GetWindowPosition(anchor);
    var rootPosition = GetWindowPosition(Root);
    return new Rect(anchorPosition.X - rootPosition.X, anchorPosition.Y - rootPosition.Y, anchor.Width, anchor.Height);
  }

  private void WatchRoot()
  {
    if (ReferenceEquals(observedRoot, Root))
    {
      return;
    }

    StopWatchingRoot();
    observedRoot = Root;
    observedRoot.SizeChanged += OnRootSizeChanged;
  }

  private void StopWatchingRoot()
  {
    if (observedRoot is not null)
    {
      observedRoot.SizeChanged -= OnRootSizeChanged;
      observedRoot = null;
    }
  }

  // Dispatch lets the layout pass finish, so the anchor has its new position.
  private void OnRootSizeChanged(object? sender, EventArgs e) => Dispatcher.Dispatch(PlaceAfterResize);

  // A menu with no backdrop stays open while the page scrolls, so it follows its anchor.
  private void WatchScrolls(VisualElement anchor)
  {
    StopWatchingScrolls();
    for (var ancestor = anchor.Parent; ancestor is not null && !ReferenceEquals(ancestor, Root); ancestor = ancestor.Parent)
    {
      switch (ancestor)
      {
        case ScrollView scrollView:
          scrollView.Scrolled += OnScrollViewScrolled;
          watchedScrollers.Add(scrollView);
          break;
        case ItemsView itemsView:
          itemsView.Scrolled += OnItemsViewScrolled;
          watchedScrollers.Add(itemsView);
          break;
      }
    }
  }

  private void StopWatchingScrolls()
  {
    foreach (var scroller in watchedScrollers)
    {
      switch (scroller)
      {
        case ScrollView scrollView:
          scrollView.Scrolled -= OnScrollViewScrolled;
          break;
        case ItemsView itemsView:
          itemsView.Scrolled -= OnItemsViewScrolled;
          break;
      }
    }

    watchedScrollers.Clear();
  }

  private void OnScrollViewScrolled(object? sender, ScrolledEventArgs e) => Dispatcher.Dispatch(PlaceAfterResize);

  private void OnItemsViewScrolled(object? sender, ItemsViewScrolledEventArgs e) => Dispatcher.Dispatch(PlaceAfterResize);

  // A recycled list cell holds another row now, so the menu closes instead of moving to it.
  private void PlaceAfterResize()
  {
    if (!IsOpen)
    {
      return;
    }

    if (anchorReference is null
      || !anchorReference.TryGetTarget(out var anchor)
      || anchor.Handler is null
      || !Equals(anchor.BindingContext, anchorBindingContext))
    {
      Close();
      return;
    }

    Place();
  }

  // A tap on another button closes this menu and presses that button, so its menu opens in one tap. A tap on this menu's own anchor only closes.
  private void OnBackdropTapped(object? sender, TappedEventArgs e)
  {
    var anchor = anchorReference is not null && anchorReference.TryGetTarget(out var target) ? target : null;
    var tapInRoot = e.GetPosition(Root);
    var button = tapInRoot is Point pointInRoot ? FindButtonAt(pointInRoot) : null;
    if (tapInRoot is Point tapped && button is null)
    {
      BackdropTapped?.Invoke(this, new ActionMenuBackdropTappedEventArgs(tapped));
    }

    Close();
    switch (button)
    {
      case Button pressed when !ReferenceEquals(pressed, anchor):
        ((IButton)pressed).Clicked();
        break;
      case SvgButton pressed when !ReferenceEquals(pressed, anchor):
        _ = pressed.PressAsync();
        break;
      case NavigationMenuItem pressed when !ReferenceEquals(pressed, anchor):
        pressed.Press();
        break;
    }
  }

  // The top-most enabled button under a point in root units; the overlay and hidden views are skipped.
  private VisualElement? FindButtonAt(Point pointInRoot) =>
    VisibleDescendants(Root)
      .Where(element => element is Button or SvgButton or NavigationMenuItem)
      .LastOrDefault(element => element.IsEnabled
        && element.Handler is not null
        && element.Width > 0
        && element.Height > 0
        && AnchorBoundsInRoot(element).Contains(pointInRoot)
        && IsInsideScrollViewports(element, pointInRoot));

  // A button scrolled out of its list or scroll view must not catch a tap on what now covers that spot.
  private bool IsInsideScrollViewports(Element element, Point pointInRoot)
  {
    for (var ancestor = element.Parent; ancestor is not null && !ReferenceEquals(ancestor, Root); ancestor = ancestor.Parent)
    {
      if (ancestor is ScrollView or ItemsView && !AnchorBoundsInRoot((VisualElement)ancestor).Contains(pointInRoot))
      {
        return false;
      }
    }

    return true;
  }

  // Hidden and input-transparent views cannot take a tap, so they and their cascading children are skipped.
  private IEnumerable<VisualElement> VisibleDescendants(IVisualTreeElement parent)
  {
    foreach (var child in parent.GetVisualChildren().OfType<VisualElement>())
    {
      if (ReferenceEquals(child, this) || !child.IsVisible || child.Opacity == 0 || (child.InputTransparent && child is not Layout { CascadeInputTransparent: false }))
      {
        continue;
      }

      yield return child;
      foreach (var descendant in VisibleDescendants(child))
      {
        yield return descendant;
      }
    }
  }

  private void OnBackdropPanned(object? sender, PanUpdatedEventArgs e) => Close();

  // The page that holds the overlay can change between loads, so the hook follows each load.
  private void OnLoaded(object? sender, EventArgs e)
  {
    DetachFromHostPage();
    hostPage = FindHostPage();
    if (hostPage is not null)
    {
      hostPage.Disappearing += OnHostPageDisappearing;
    }
  }

  private void OnUnloaded(object? sender, EventArgs e)
  {
    DetachFromHostPage();
    Close();
    StopWatchingRoot();
  }

  private void OnHostPageDisappearing(object? sender, EventArgs e) => Close();

  private void DetachFromHostPage()
  {
    if (hostPage is not null)
    {
      hostPage.Disappearing -= OnHostPageDisappearing;
      hostPage = null;
    }
  }

  private Page? FindHostPage()
  {
    for (var element = Parent; element is not null; element = element.Parent)
    {
      if (element is Page page)
      {
        return page;
      }
    }

    return null;
  }

  // The row closes the menu before its command runs, so the command sees a closed menu. A sub-menu row and the back row keep it open.
  private void OnItemTapped(object? sender, NavigationLink link)
  {
    if (link.HasChildren)
    {
      parentMenus.Push(Items ?? []);
      ShowLevel([new NavigationLink(CscIcons.BackArrow, link.Title ?? string.Empty, backCommand, automationId: BackRowAutomationId), .. link.Children!]);
      return;
    }

    if (!ReferenceEquals(link.Command, backCommand))
    {
      Close(link);
    }
  }

  private void ShowParentMenu()
  {
    if (isOpen && parentMenus.TryPop(out var items))
    {
      ShowLevel(items);
    }
  }

  // The same anchor and context; the next layout pass sizes and places the new rows, as an open does.
  private void ShowLevel(IReadOnlyList<NavigationLink> items)
  {
    Items = items;
    ConcealMenu();
    menu.MaximumHeightRequest = double.PositiveInfinity;
    InvalidateMeasure();
  }

  private void OnMessageTapped(object? sender, TappedEventArgs e) => Close();

  /// <summary>Top-left of an element in window units. Works inside a CollectionView cell.</summary>
  private static Point GetWindowPosition(VisualElement element)
  {
#if ANDROID
    if (element.Handler?.PlatformView is Android.Views.View view)
    {
      var location = new int[2];
      view.GetLocationInWindow(location);
      var density = view.Context?.Resources?.DisplayMetrics?.Density ?? 1;
      return new Point(location[0] / density, location[1] / density);
    }
#elif WINDOWS
    if (element.Handler?.PlatformView is Microsoft.UI.Xaml.UIElement view)
    {
      var point = view.TransformToVisual(null).TransformPoint(new Windows.Foundation.Point(0, 0));
      return new Point(point.X, point.Y);
    }
#elif IOS || MACCATALYST
    if (element.Handler?.PlatformView is UIKit.UIView view)
    {
      var point = view.ConvertPointToView(CoreGraphics.CGPoint.Empty, null);
      return new Point(point.X, point.Y);
    }
#endif
    return Point.Zero;
  }

  // The grid's own layout, then the placement, once the menu has its frame for this pass.
  private sealed class PlacingLayoutManager(ILayoutManager gridLayout, Action placeMenu) : ILayoutManager
  {
    public Size Measure(double widthConstraint, double heightConstraint) => gridLayout.Measure(widthConstraint, heightConstraint);

    public Size ArrangeChildren(Rect bounds)
    {
      var size = gridLayout.ArrangeChildren(bounds);
      placeMenu();
      return size;
    }
  }
}
