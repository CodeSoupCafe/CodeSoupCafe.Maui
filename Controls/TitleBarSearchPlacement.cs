namespace CodeSoupCafe.Maui.Controls;

/// <summary>Puts a page's search box in the title bar on a wide screen, and in its own row under the title bar on a phone. The row slides away on a scroll down and back on a scroll up.</summary>
public sealed class TitleBarSearchPlacement
{
  private const string SlideAnimationName = nameof(TitleBarSearchPlacement);
  private const uint SlideLengthMilliseconds = 200;
  private const double SlideTriggerDistance = 48;

  private readonly View searchBar;
  private readonly Layout? titleBarSlot;
  private readonly Layout pageRowSlot;
  private readonly double titleBarMinWidth;
  private bool isRowShown = true;
  private double shownRowHeight;
  private ScrollView? lastScrollView;
  private double lastScrollY;
  private double directionTravel;

  /// <param name="searchBar">The search box, or a row that holds it with other controls such as sort headers.</param>
  /// <param name="titleBarMinWidth">The page width from which the search box sits in the title bar.</param>
  public TitleBarSearchPlacement(View searchBar, Layout titleBarSlot, Layout pageRowSlot, double titleBarMinWidth)
  {
    this.searchBar = searchBar;
    this.titleBarSlot = titleBarSlot;
    this.pageRowSlot = pageRowSlot;
    this.titleBarMinWidth = titleBarMinWidth;
  }

  /// <summary>A page with no title bar slot: the search row stays in the page at every width and only slides.</summary>
  public TitleBarSearchPlacement(View searchBar, Layout pageRowSlot)
  {
    this.searchBar = searchBar;
    this.pageRowSlot = pageRowSlot;
    titleBarMinWidth = double.PositiveInfinity;
  }

  /// <summary>Moves the one search box to the slot for this page width. The page row shows only while it holds the search box.</summary>
  public void Place(double pageWidth)
  {
    var slot = titleBarSlot is not null && pageWidth >= titleBarMinWidth ? titleBarSlot : pageRowSlot;
    if (searchBar.Parent == slot) return;

    (searchBar.Parent as Layout)?.Remove(searchBar);
    slot.Add(searchBar);
    pageRowSlot.IsVisible = slot == pageRowSlot;
    ShowRowNow();
  }

  /// <summary>A scroll of the page's list: the row slides away on a scroll down, and back on a scroll up or at the top.</summary>
  public void FollowScroll(bool isAtTop, double verticalDelta)
  {
    if (searchBar.Parent != pageRowSlot) return;

    if (isAtTop)
    {
      directionTravel = 0;
      SlideRow(show: true);
      return;
    }

    if (verticalDelta == 0) return;

    // Travel adds up while the direction holds; a reverse starts it again, so slow-scroll wobble never flips the row.
    directionTravel = Math.Sign(verticalDelta) == Math.Sign(directionTravel) ? directionTravel + verticalDelta : verticalDelta;
    if (Math.Abs(directionTravel) < SlideTriggerDistance) return;

    if (directionTravel < 0) SlideRow(show: true);
    else if (!HoldsFocus(searchBar)) SlideRow(show: false);
  }

  /// <summary>A scroll of a page's ScrollView, which reports no delta of its own.</summary>
  public void FollowScroll(ScrollView scrollView)
  {
    var scrollY = scrollView.ScrollY;
    var verticalDelta = scrollView == lastScrollView ? scrollY - lastScrollY : 0;
    lastScrollView = scrollView;
    lastScrollY = scrollY;

    // The row slide grows the viewport, which pulls ScrollY back at the bottom; that is no scroll up.
    if (verticalDelta < 0 && scrollY >= scrollView.ContentSize.Height - scrollView.Height - 1) verticalDelta = 0;
    FollowScroll(scrollY <= 0, verticalDelta);
  }

  /// <summary>Slides the row back for a newly shown tab, which raises no scroll of its own.</summary>
  public void Reveal()
  {
    if (searchBar.Parent == pageRowSlot) SlideRow(show: true);
  }

  /// <summary>Android sums scroll deltas into VerticalOffset, which drifts when rows insert above, so ask the native list.</summary>
  public static bool IsAtTop(ItemsView list, ItemsViewScrolledEventArgs eventArgs)
  {
#if ANDROID
    return list.Handler?.PlatformView is AndroidX.RecyclerView.Widget.RecyclerView recycler && !recycler.CanScrollVertically(-1);
#else
    return eventArgs.VerticalOffset <= 0;
#endif
  }

  // The row stays while the search box, or any input in the row, has focus.
  private static bool HoldsFocus(IVisualTreeElement element) =>
    element is VisualElement { IsFocused: true } || element.GetVisualChildren().Any(HoldsFocus);

  private void SlideRow(bool show)
  {
    if (show == isRowShown) return;

    // The auto height is read only while no slide holds the row.
    if (!show && pageRowSlot.HeightRequest < 0)
    {
      if (pageRowSlot.Height <= 0) return;
      shownRowHeight = pageRowSlot.Height;
    }

    var fullHeight = shownRowHeight;
    if (fullHeight <= 0) return;

    // A slide cut short starts from the height it reached; the laid-out height lags one pass behind.
    var startHeight = pageRowSlot.HeightRequest < 0 ? pageRowSlot.Height : pageRowSlot.HeightRequest;
    isRowShown = show;
    var animation = new Animation(
      height =>
      {
        pageRowSlot.HeightRequest = height;
        pageRowSlot.Opacity = height / fullHeight;
        searchBar.TranslationY = height - fullHeight;
      },
      startHeight,
      show ? fullHeight : 0);

    pageRowSlot.AbortAnimation(SlideAnimationName);
    pageRowSlot.Animate(SlideAnimationName, animation, length: SlideLengthMilliseconds, easing: Easing.CubicOut,
      finished: (_, cancelled) =>
      {
        if (show && !cancelled) ShowRowNow();
      });
  }

  private void ShowRowNow()
  {
    pageRowSlot.AbortAnimation(SlideAnimationName);
    isRowShown = true;
    pageRowSlot.HeightRequest = -1;
    pageRowSlot.Opacity = 1;
    searchBar.TranslationY = 0;
  }
}
