namespace CodeSoupCafe.Maui.Controls;

using CodeSoupCafe.Maui.Behaviors;
#if ANDROID
using Microsoft.Maui.Platform;
#endif

/// <summary>Puts the search box in the title bar on a wide screen, and on a phone in a layer that floats over the content and hides its search part on a scroll down.</summary>
public sealed class TitleBarSearchPlacement
{
  private const string FrameAnimationName = nameof(TitleBarSearchPlacement);
  private const uint FrameLoopLengthMilliseconds = 250;

  // Each frame closes the gap to the target by 1 - e^(-elapsed / time constant), so the layer moves faster when the scroll is faster.
  private const double SmoothingTimeConstantMilliseconds = 45;
  private const double ArrivedDistance = 0.5;

  // One scroll step this long is a fast flick; the layer skips to the end the flick heads for.
  private const double FlickDistance = 24;
  private static readonly TimeSpan TestFrameInterval = TimeSpan.FromMilliseconds(16);
#if ANDROID

  // SwipeRefreshLayout's own spinner size and pull distance, in device-independent units.
  private const double SpinnerDiameter = 40;
  private const double SpinnerTravel = 64;
#endif

  private readonly View? titleBarSearch;
  private readonly View pageRowSearch;
  private readonly Layout pageRowSlot;
  private readonly View layer;
  private readonly double titleBarMinWidth;
  private readonly IDispatcher? dispatcherOverride;
  private readonly List<Action> spaceUpdates = [];
  private readonly List<View> movingContent = [];
  private ScrollSettleDetector? settleDetector;
  private double hiddenDistance;
  private double targetHiddenDistance;
  private bool isFrameLoopRunning;
  private bool isInTitleBar;
  private double scrollTravel;
  private ScrollView? lastScrollView;
  private double lastScrollY;

  /// <summary>A page with a search box in the title bar and a second one in the page row slot. Only one shows; neither moves, because a move across the Shell title view changes the handler and crashes a live SearchBar.</summary>
  /// <param name="titleBarSearch">The search box in the title bar.</param>
  /// <param name="pageRowSearch">The search box in the page row slot, or a row that holds it with other controls such as sort headers.</param>
  /// <param name="titleBarMinWidth">The page width from which the title bar search box shows.</param>
  /// <param name="layer">The view that floats over the content: the page row slot, or a stack with the slot first and rows that stay visible under it.</param>
  public TitleBarSearchPlacement(View titleBarSearch, View pageRowSearch, Layout pageRowSlot, double titleBarMinWidth, View? layer = null)
  {
    this.titleBarSearch = titleBarSearch;
    this.pageRowSearch = pageRowSearch;
    this.pageRowSlot = pageRowSlot;
    this.titleBarMinWidth = titleBarMinWidth;
    this.layer = layer ?? pageRowSlot;
    isInTitleBar = !pageRowSlot.IsVisible;
    WatchLayerSize();
  }

  /// <summary>A page with no title bar search box: the search box stays in the page layer at every width.</summary>
  public TitleBarSearchPlacement(View searchBar, Layout pageRowSlot, View? layer = null)
  {
    pageRowSearch = searchBar;
    this.pageRowSlot = pageRowSlot;
    this.layer = layer ?? pageRowSlot;
    titleBarMinWidth = double.PositiveInfinity;
    isInTitleBar = !pageRowSlot.IsVisible;
    WatchLayerSize();
  }

  // Tests drive the settle poll and the frames with their own dispatcher.
  internal TitleBarSearchPlacement(View searchBar, Layout pageRowSlot, IDispatcher dispatcher, View? layer = null)
    : this(searchBar, pageRowSlot, layer)
  {
    dispatcherOverride = dispatcher;
  }

  /// <summary>Shows the search box for this page width: the title bar one on a wide page, the page row slot on a narrow page.</summary>
  public void Place(double pageWidth)
  {
    var isWide = titleBarSearch is not null && pageWidth >= titleBarMinWidth;
    if (isWide == isInTitleBar) return;

    isInTitleBar = isWide;
    if (titleBarSearch is not null) titleBarSearch.IsVisible = isWide;
    pageRowSlot.IsVisible = !isWide;
    ShowLayerNow();
    UpdateSpace();
  }

  /// <summary>Keeps the top of a list clear as tall as the layer, so its first row starts below the layer. The list must have no header of its own.</summary>
  public void ReserveSpace(StructuredItemsView list)
  {
    if (list.Header is not null) throw new InvalidOperationException("The list already has a header; the search layer needs it for its space.");

#if IOS || MACCATALYST
    // iOS keeps a list header's first height until it scrolls out of view and back (dotnet/maui #30924), so a header
    // spacer left the first row under the layer once the layer grew. On iOS the list, with its RefreshView, sits below
    // the layer instead and moves up with it, which is plain layout.
    MoveWithLayer(list.Parent as RefreshView ?? (View)list);
#else
    // A plain transparent view: an app-wide BoxView style would color a BoxView.
    var spacer = new ContentView { HeightRequest = 0, BackgroundColor = Colors.Transparent };
    list.Header = spacer;
    spaceUpdates.Add(() => spacer.HeightRequest = LayerSpace);
    UpdateSpace();
#endif
  }

  /// <summary>Gives a ScrollView top padding as tall as the layer, so its content starts below the layer.</summary>
  public void ReserveSpace(ScrollView scrollView)
  {
    var padding = scrollView.Padding;
    spaceUpdates.Add(() => scrollView.Padding = new Thickness(padding.Left, padding.Top + LayerSpace, padding.Right, padding.Bottom));
    UpdateSpace();
  }

  /// <summary>Content with fixed rows of its own starts below the layer and moves up with it. A clipped parent hides the part that moves past the bottom.</summary>
  public void MoveWithLayer(View content)
  {
    var margin = content.Margin;
    movingContent.Add(content);
    spaceUpdates.Add(() => content.Margin = new Thickness(margin.Left, margin.Top + LayerSpace, margin.Right, margin.Bottom - HidableDistance));
    UpdateSpace();
  }

  /// <summary>A scroll of the page's list: the target moves by the scroll distance, and the layer shows fully at the top.</summary>
  public void FollowScroll(bool isAtTop, double verticalDelta)
  {
    if (isInTitleBar) return;

    if (isAtTop)
    {
      MoveTo(0);
      return;
    }

    if (verticalDelta == 0) return;

    // The settle poll needs a position; the summed deltas serve as one.
    scrollTravel += verticalDelta;
    SettleDetector.OnScrolled(scrollTravel);

    // The layer stays while the search box, or any input in it, has focus.
    if (verticalDelta > 0 && HoldsFocus(pageRowSearch)) return;

    var isFlick = Math.Abs(verticalDelta) >= FlickDistance;
    MoveTo(isFlick ? (verticalDelta > 0 ? HidableDistance : 0) : targetHiddenDistance + verticalDelta);
  }

  /// <summary>A swipe up anywhere on the container hides the search part, and a swipe down shows it. A list keeps its own touches.</summary>
  public void WatchSwipes(View container)
  {
    container.GestureRecognizers.Add(CreateSwipeRecognizer(SwipeDirection.Up));
    container.GestureRecognizers.Add(CreateSwipeRecognizer(SwipeDirection.Down));
  }

  /// <summary>A scroll of a page's ScrollView, which reports no delta of its own.</summary>
  public void FollowScroll(ScrollView scrollView)
  {
    var scrollY = scrollView.ScrollY;
    var verticalDelta = scrollView == lastScrollView ? scrollY - lastScrollY : 0;
    lastScrollView = scrollView;
    lastScrollY = scrollY;
    FollowScroll(scrollY <= 0, verticalDelta);
  }

  /// <summary>Brings the layer back for a newly shown tab, which raises no scroll of its own.</summary>
  public void Reveal()
  {
    if (!isInTitleBar) MoveTo(0);
  }

  /// <summary>Starts the pull-to-refresh spinner below the shown layer, so the layer does not cover it.</summary>
  public void KeepRefreshSpinnerBelow(RefreshView refreshView)
  {
#if ANDROID
    var appliedOffsets = (Start: int.MinValue, End: int.MinValue);
    void Apply()
    {
      if (refreshView.Handler?.PlatformView is not AndroidX.SwipeRefreshLayout.Widget.SwipeRefreshLayout swipeLayout) return;
      var context = swipeLayout.Context!;
      var layerPixels = (int)context.ToPixels(LayerSpace);
      var offsets = (Start: layerPixels - (int)context.ToPixels(SpinnerDiameter), End: layerPixels + (int)context.ToPixels(SpinnerTravel));

      // A new offset resets a running spinner, so it is set only when it changes.
      if (offsets == appliedOffsets) return;
      appliedOffsets = offsets;
      swipeLayout.SetProgressViewOffset(false, offsets.Start, offsets.End);
    }

    refreshView.HandlerChanged += (_, _) => Apply();
    spaceUpdates.Add(Apply);
    Apply();
#endif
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

  // The full layer height, which the content keeps clear at its top.
  private double LayerSpace => layer.IsVisible && layer.Height > 0 ? layer.Height : 0;

  // How far the layer moves up: its search part only, so the rows under the slot stay visible.
  private double HidableDistance
  {
    get
    {
      if (!pageRowSlot.IsVisible || isInTitleBar) return 0;
      var distance = layer == pageRowSlot ? layer.Height : pageRowSlot.Frame.Bottom + pageRowSlot.Margin.Bottom;
      return Math.Max(0, distance);
    }
  }

  private ScrollSettleDetector SettleDetector => settleDetector ??= new ScrollSettleDetector(
    Dispatcher,
    static () => { },
    static () => { },
    OnScrollSettled);

  private IDispatcher Dispatcher =>
    dispatcherOverride ?? layer.Dispatcher ?? throw new InvalidOperationException("The search layer has no dispatcher.");

  private static bool HoldsFocus(IVisualTreeElement element) =>
    element is VisualElement { IsFocused: true } || element.GetVisualChildren().Any(HoldsFocus);

  private SwipeGestureRecognizer CreateSwipeRecognizer(SwipeDirection direction)
  {
    var recognizer = new SwipeGestureRecognizer { Direction = direction };
    recognizer.Swiped += (_, _) => OnSwiped(direction);
    return recognizer;
  }

  private void OnSwiped(SwipeDirection direction)
  {
    if (isInTitleBar) return;
    if (direction == SwipeDirection.Down) MoveTo(0);
    else if (!HoldsFocus(pageRowSearch)) MoveTo(HidableDistance);
  }

  private void WatchLayerSize()
  {
    layer.SizeChanged += (_, _) => OnLayerSizeChanged();
    if (layer != pageRowSlot) pageRowSlot.SizeChanged += (_, _) => OnLayerSizeChanged();
  }

  // A new size moves the spaces, and a layer hidden past its new stop point eases back to it.
  private void OnLayerSizeChanged()
  {
    UpdateSpace();
    if (targetHiddenDistance > HidableDistance) MoveTo(targetHiddenDistance);
  }

  private void UpdateSpace()
  {
    foreach (var update in spaceUpdates) update();
  }

  // A layer left part way hides when half or more of its search part is gone, and shows otherwise.
  private void OnScrollSettled()
  {
    var hidableDistance = HidableDistance;
    if (targetHiddenDistance <= 0 || targetHiddenDistance >= hidableDistance) return;
    MoveTo(targetHiddenDistance >= hidableDistance / 2 && !HoldsFocus(pageRowSearch) ? hidableDistance : 0);
  }

  private void MoveTo(double distance)
  {
    targetHiddenDistance = Math.Clamp(distance, 0, HidableDistance);
    if (isFrameLoopRunning || targetHiddenDistance == hiddenDistance) return;

    isFrameLoopRunning = true;
    StartFrames();
  }

  // Frames come from the animation ticker, which runs on the display refresh; it stops when the layer reaches its target.
  private void StartFrames()
  {
    if (dispatcherOverride is not null)
    {
      dispatcherOverride.StartTimer(TestFrameInterval, () => StepFrame(TestFrameInterval.TotalMilliseconds));
      return;
    }

    // With system animations off the ticker gives no frames, so the layer goes to its target at once.
    var animationManager = layer.Handler?.MauiContext?.Services.GetService<Microsoft.Maui.Animations.IAnimationManager>();
    if (animationManager?.Ticker.SystemEnabled == false)
    {
      hiddenDistance = targetHiddenDistance;
      ApplyTranslation();
      isFrameLoopRunning = false;
      return;
    }

    var lastProgress = 0d;
    layer.Animate(
      FrameAnimationName,
      new Animation(progress =>
      {
        var elapsedProgress = progress >= lastProgress ? progress - lastProgress : progress + 1 - lastProgress;
        lastProgress = progress;
        StepFrame(elapsedProgress * FrameLoopLengthMilliseconds);
      }),
      length: FrameLoopLengthMilliseconds,
      easing: Easing.Linear,
      repeat: () => isFrameLoopRunning);
  }

  private bool StepFrame(double elapsedMilliseconds)
  {
    if (!isFrameLoopRunning) return false;

    var gap = targetHiddenDistance - hiddenDistance;
    hiddenDistance = Math.Abs(gap) <= ArrivedDistance
      ? targetHiddenDistance
      : hiddenDistance + gap * (1 - Math.Exp(-elapsedMilliseconds / SmoothingTimeConstantMilliseconds));
    ApplyTranslation();
    isFrameLoopRunning = hiddenDistance != targetHiddenDistance;
    return isFrameLoopRunning;
  }

  private void ApplyTranslation()
  {
    layer.TranslationY = -hiddenDistance;
    foreach (var content in movingContent) content.TranslationY = -hiddenDistance;
  }

  private void ShowLayerNow()
  {
    layer.AbortAnimation(FrameAnimationName);
    isFrameLoopRunning = false;
    hiddenDistance = 0;
    targetHiddenDistance = 0;
    ApplyTranslation();
  }
}
