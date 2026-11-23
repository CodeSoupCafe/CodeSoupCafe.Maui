namespace CodeSoupCafe.Maui.Controls;

using CodeSoupCafe.Maui.Models;

/// <summary>The one popover menu a page uses. Place it last in a root grid, spanning every row. Its rows are NavigationMenuItem in Row size, or OpenMessage shows a short text instead. A tap or a drag outside the menu, or leaving the page, closes it. After a rotation or a resize it moves back to its anchor.</summary>
public partial class ActionMenuOverlay : Grid
{
  // Used only when the menu measures to nothing before it shows.
  private const double FallbackMenuWidth = 220;
  private const double FallbackRowHeight = 56;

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
  private NavigationMenuItem? rowAwaitingLayout;

  public ActionMenuOverlay()
  {
    InitializeComponent();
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

  public bool IsOpen => IsVisible;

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
    // The overlay is collapsed until it shows, so the tap is read against its parent, which is always laid out.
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

  /// <summary>Opens under the anchor, or above it when the menu does not fit below; the right edges line up. For a button, which has no tap position.</summary>
  public void Open(VisualElement anchor, IReadOnlyList<NavigationLink> items, object? context = null)
  {
    ArgumentNullException.ThrowIfNull(anchor);
    Show(anchor, MenuPlacement.AnchorEdge, Point.Zero, items, context, showsBackdrop: true);
  }

  /// <summary>Opens a short text in place of the rows, under the anchor like a button menu. For an info button.</summary>
  public void OpenMessage(VisualElement anchor, string text, object? context = null)
  {
    ArgumentNullException.ThrowIfNull(anchor);
    ArgumentException.ThrowIfNullOrWhiteSpace(text);
    SetMessage(text, context);
    ShowBackdrop(true);
    Anchor(anchor, MenuPlacement.AnchorEdge, Point.Zero);
  }

  public void Close() => Close(null);

  private void Close(NavigationLink? ranItem)
  {
    if (!IsVisible)
    {
      return;
    }

    IsVisible = false;
    StopWatchingRoot();
    StopAwaitingRowLayout();
    anchorReference = null;
    anchorBindingContext = null;
    var context = Context;
    Context = null;
    Closed?.Invoke(this, new ActionMenuClosedEventArgs(context, ranItem));
  }

  // The parent grid the overlay fills; its size and position are valid while the overlay is collapsed.
  private VisualElement Root => Parent as VisualElement ?? this;

  private bool IsLaidOut => Root.Width > 0 && Root.Height > 0;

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

  private void Anchor(VisualElement anchor, MenuPlacement menuPlacement, Point pointInAnchor)
  {
    anchorReference = new WeakReference<VisualElement>(anchor);
    anchorBindingContext = anchor.BindingContext;
    placement = menuPlacement;
    positionInAnchor = pointInAnchor;
    WatchRoot();
    Place();
  }

  // Menus on one page share the overlay, so a menu for another context first closes the open one and its owner hears it.
  private void SetMenu(IReadOnlyList<NavigationLink> items, object? context)
  {
    ArgumentNullException.ThrowIfNull(items);
    CloseOtherContext(context);
    Items = items;
    messageScroll.IsVisible = false;
    rows.IsVisible = true;
    Context = context;
  }

  // No rows, so the height cap keeps the measured text height. The text width follows the menu style, so it measures wrapped.
  private void SetMessage(string text, object? context)
  {
    CloseOtherContext(context);
    Items = [];
    message.Text = text;
    message.MaximumWidthRequest = menu.MaximumWidthRequest - menu.Padding.HorizontalThickness - menu.StrokeThickness * 2;
    rows.IsVisible = false;
    messageScroll.IsVisible = true;
    Context = context;
  }

  private void CloseOtherContext(object? context)
  {
    if (IsVisible && !Equals(Context, context))
    {
      Close();
    }
  }

  // The one placement path, for an open and for a resize.
  private void Place()
  {
    if (!IsLaidOut || anchorReference is null || !anchorReference.TryGetTarget(out var anchor))
    {
      ShowAtTop();
      return;
    }

    var menuSize = MenuSize();
    var rootSize = new Size(Root.Width, Root.Height);
    var anchorInRoot = AnchorBoundsInRoot(anchor);
    var topLeft = placement == MenuPlacement.TouchPoint
      ? MenuPlacementCalculator.AtTouch(new Point(anchorInRoot.X + positionInAnchor.X, anchorInRoot.Y + positionInAnchor.Y), menuSize, rootSize)
      : MenuPlacementCalculator.BelowAnchor(anchorInRoot, menuSize, rootSize);
    menu.Margin = new Thickness(topLeft.X, topLeft.Y, 0, 0);
    IsVisible = true;
    if (rows.IsVisible && LaidOutRowsHeight() is null)
    {
      PlaceAgainWhenRowsLayOut();
    }
  }

  // New rows have no size until their first layout pass, so the menu is placed again with their real heights.
  private void PlaceAgainWhenRowsLayOut()
  {
    StopAwaitingRowLayout();
    if (Items is not { Count: > 0 } links || rows.ViewFor(links[^1]) is not { } row)
    {
      return;
    }

    rowAwaitingLayout = row;
    row.SizeChanged += OnAwaitedRowSizeChanged;
  }

  private void OnAwaitedRowSizeChanged(object? sender, EventArgs e)
  {
    StopAwaitingRowLayout();
    Dispatcher.Dispatch(() =>
    {
      if (IsOpen)
      {
        Place();
      }
    });
  }

  private void StopAwaitingRowLayout()
  {
    if (rowAwaitingLayout is not null)
    {
      rowAwaitingLayout.SizeChanged -= OnAwaitedRowSizeChanged;
      rowAwaitingLayout = null;
    }
  }

  // The rows' laid-out height with their margins, or null while any row has no size yet.
  private double? LaidOutRowsHeight()
  {
    var height = 0.0;
    foreach (var link in Items ?? [])
    {
      if (rows.ViewFor(link) is not { Height: > 0 } row)
      {
        return null;
      }

      height += row.Height + row.Margin.VerticalThickness;
    }

    return height;
  }

  // Not laid out yet: show it at the top; the first root size change places it.
  private void ShowAtTop()
  {
    menu.Margin = new Thickness(0);
    IsVisible = true;
  }

  // Rows use their laid-out heights; before their first layout pass they can measure to nothing on Android, so the row estimate stands in.
  private Size MenuSize()
  {
    // A measure includes the margin, so the last position must not inflate it.
    menu.Margin = new Thickness(0);
    menu.MaximumHeightRequest = Root.Height;
    var rowCount = Items?.Count ?? 0;
    var chromeHeight = menu.Padding.VerticalThickness + menu.StrokeThickness * 2;
    var measured = menu.Measure(Root.Width, Root.Height);
    var measuredContentHeight = measured.Height - chromeHeight;
    var contentHeight = messageScroll.IsVisible
      ? (measuredContentHeight > 0 ? measuredContentHeight : FallbackRowHeight)
      : LaidOutRowsHeight() ?? (measuredContentHeight > 0 ? measuredContentHeight : rowCount * (FallbackRowHeight + rows.ItemSpacing));
    var width = measured.Width > 0 ? measured.Width : FallbackMenuWidth;

    // A long list stops at MaxVisibleRows and scrolls inside the menu.
    var height = MenuPlacementCalculator.CappedHeight(contentHeight + chromeHeight, rowCount, chromeHeight, Root.Height);
    menu.MaximumHeightRequest = height;
    return new Size(width, height);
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

  // The row closes the menu before its command runs, so the command sees a closed menu.
  private void OnItemTapped(object? sender, NavigationLink link) => Close(link);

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
}
