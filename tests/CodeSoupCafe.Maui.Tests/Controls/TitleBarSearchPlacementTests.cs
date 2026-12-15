using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Tests.Behaviors;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class TitleBarSearchPlacementTests
{
  private const double TitleBarMinWidth = 600;
  private const double LayerHeight = 90;
  private const double SearchHeight = 56;
  private const int EnoughFrames = 100;

  [Fact]
  public void Place_Wide_ShowsTitleBarSearchAndHidesPageRow()
  {
    var titleBarSearch = new SearchBar { IsVisible = false };
    var pageRowSearch = new SearchBar();
    var pageRowSlot = new Grid { pageRowSearch };
    var placement = new TitleBarSearchPlacement(titleBarSearch, pageRowSearch, pageRowSlot, TitleBarMinWidth);

    placement.Place(TitleBarMinWidth);

    titleBarSearch.IsVisible.Should().BeTrue();
    pageRowSlot.IsVisible.Should().BeFalse();
  }

  [Fact]
  public void Place_Narrow_ShowsPageRowAndHidesTitleBarSearch()
  {
    var titleBarSearch = new SearchBar();
    var pageRowSearch = new SearchBar();
    var pageRowSlot = new Grid { pageRowSearch };
    pageRowSlot.IsVisible = false;
    var placement = new TitleBarSearchPlacement(titleBarSearch, pageRowSearch, pageRowSlot, TitleBarMinWidth);

    placement.Place(TitleBarMinWidth - 1);

    titleBarSearch.IsVisible.Should().BeFalse();
    pageRowSlot.IsVisible.Should().BeTrue();
  }

  [Fact]
  public void Place_WidthCrossesBreakpointBothWays_NeitherSearchBoxChangesParent()
  {
    var titleBarSearch = new SearchBar();
    var titleBarSlot = new Grid { titleBarSearch };
    var pageRowSearch = new SearchBar();
    var pageRowSlot = new Grid { pageRowSearch };
    pageRowSlot.IsVisible = false;
    var placement = new TitleBarSearchPlacement(titleBarSearch, pageRowSearch, pageRowSlot, TitleBarMinWidth);

    placement.Place(TitleBarMinWidth - 1);
    placement.Place(TitleBarMinWidth);
    placement.Place(TitleBarMinWidth - 1);

    titleBarSearch.Parent.Should().BeSameAs(titleBarSlot);
    pageRowSearch.Parent.Should().BeSameAs(pageRowSlot);
  }

  [Fact]
  public void Place_NoTitleBarSlot_KeepsSearchRowInPageAtEveryWidth()
  {
    var searchRow = new VerticalStackLayout { new SearchBar(), new Grid() };
    var pageRowSlot = new Grid { searchRow };
    var placement = new TitleBarSearchPlacement(searchRow, pageRowSlot);

    placement.Place(double.MaxValue);

    searchRow.Parent.Should().BeSameAs(pageRowSlot);
    pageRowSlot.IsVisible.Should().BeTrue();
  }

  [Fact]
  public void FollowScroll_ScrollDown_FirstFrameMovesLayerPartWay()
  {
    var (dispatcher, layer, placement) = CreateLayer();

    placement.FollowScroll(isAtTop: false, verticalDelta: 20);
    dispatcher.Tick();

    layer.TranslationY.Should().BeInRange(-19, -1);
  }

  [Fact]
  public void FollowScroll_FastFlickDown_SkipsToHidden()
  {
    var (dispatcher, layer, placement) = CreateLayer();

    placement.FollowScroll(isAtTop: false, verticalDelta: 30);
    dispatcher.Tick(EnoughFrames);

    layer.TranslationY.Should().Be(-LayerHeight);
  }

  [Fact]
  public void FollowScroll_FastFlickUp_SkipsToShown()
  {
    var (dispatcher, layer, placement) = CreateLayer();

    placement.FollowScroll(isAtTop: false, verticalDelta: 200);
    dispatcher.Tick(EnoughFrames);
    placement.FollowScroll(isAtTop: false, verticalDelta: -30);
    dispatcher.Tick(EnoughFrames);

    layer.TranslationY.Should().Be(0);
  }

  [Fact]
  public void WatchSwipes_SwipeUpThenDown_HidesThenShowsSearchPart()
  {
    var (dispatcher, layer, placement) = CreateStackedLayer();
    var container = new Grid();
    placement.WatchSwipes(container);
    var swipes = container.GestureRecognizers.OfType<SwipeGestureRecognizer>().ToList();

    swipes.Single(swipe => swipe.Direction == SwipeDirection.Up).SendSwiped(container, SwipeDirection.Up);
    dispatcher.Tick(EnoughFrames);
    var hiddenTranslation = layer.TranslationY;
    swipes.Single(swipe => swipe.Direction == SwipeDirection.Down).SendSwiped(container, SwipeDirection.Down);
    dispatcher.Tick(EnoughFrames);

    hiddenTranslation.Should().Be(-SearchHeight);
    layer.TranslationY.Should().Be(0);
  }

  [Fact]
  public void FollowScroll_ScrollDownPastLayerHeight_HidesLayerFully()
  {
    var (dispatcher, layer, placement) = CreateLayer();

    placement.FollowScroll(isAtTop: false, verticalDelta: 50);
    placement.FollowScroll(isAtTop: false, verticalDelta: 200);
    dispatcher.Tick(EnoughFrames);

    layer.TranslationY.Should().Be(-LayerHeight);
    dispatcher.RunningTimerCount.Should().Be(0);
  }

  [Fact]
  public void FollowScroll_StopsUnderHalfHidden_EasesBackToShown()
  {
    var (dispatcher, layer, placement) = CreateLayer();

    placement.FollowScroll(isAtTop: false, verticalDelta: 20);
    dispatcher.Tick(EnoughFrames);

    layer.TranslationY.Should().Be(0);
    dispatcher.RunningTimerCount.Should().Be(0);
  }

  [Fact]
  public void FollowScroll_StopsHalfOrMoreHidden_EasesToHidden()
  {
    var (dispatcher, layer, placement) = CreateLayer();

    placement.FollowScroll(isAtTop: false, verticalDelta: 23);
    placement.FollowScroll(isAtTop: false, verticalDelta: 23);
    dispatcher.Tick(EnoughFrames);

    layer.TranslationY.Should().Be(-LayerHeight);
  }

  [Fact]
  public void FollowScroll_ScrollUpAfterHide_MovesLayerBackDown()
  {
    var (dispatcher, layer, placement) = CreateLayer();

    placement.FollowScroll(isAtTop: false, verticalDelta: 200);
    dispatcher.Tick(EnoughFrames);
    placement.FollowScroll(isAtTop: false, verticalDelta: -20);
    dispatcher.Tick();

    layer.TranslationY.Should().BeInRange(-LayerHeight + 1, -LayerHeight + 19);
  }

  [Fact]
  public void FollowScroll_AtTop_EasesLayerToShown()
  {
    var (dispatcher, layer, placement) = CreateLayer();

    placement.FollowScroll(isAtTop: false, verticalDelta: 200);
    dispatcher.Tick(EnoughFrames);
    placement.FollowScroll(isAtTop: true, verticalDelta: -10);
    dispatcher.Tick(EnoughFrames);

    layer.TranslationY.Should().Be(0);
  }

  [Fact]
  public void Reveal_HiddenLayer_EasesLayerToShown()
  {
    var (dispatcher, layer, placement) = CreateLayer();

    placement.FollowScroll(isAtTop: false, verticalDelta: 200);
    dispatcher.Tick(EnoughFrames);
    placement.Reveal();
    dispatcher.Tick(EnoughFrames);

    layer.TranslationY.Should().Be(0);
  }

  [Fact]
  public void FollowScroll_LayerWithRowsUnderSlot_HidesOnlyTheSearchPart()
  {
    var (dispatcher, layer, placement) = CreateStackedLayer();

    placement.FollowScroll(isAtTop: false, verticalDelta: 200);
    dispatcher.Tick(EnoughFrames);

    layer.TranslationY.Should().Be(-SearchHeight);
  }

  [Fact]
  public void ReserveSpace_List_AddsHeaderAsTallAsLayer()
  {
    var (_, _, placement) = CreateStackedLayer();
    var list = new CollectionView();

    placement.ReserveSpace(list);

    list.Header.Should().BeOfType<ContentView>().Which.HeightRequest.Should().Be(LayerHeight);
  }

  [Fact]
  public void ReserveSpace_LayerGrowsAfterList_HeaderFollowsNewHeight()
  {
    var (_, layer, placement) = CreateStackedLayer();
    var list = new CollectionView();
    placement.ReserveSpace(list);

    ((IView)layer).Arrange(new Rect(0, 0, 320, LayerHeight + SearchHeight));

    list.Header.Should().BeOfType<ContentView>().Which.HeightRequest.Should().Be(LayerHeight + SearchHeight);
  }

  [Fact]
  public void ReserveSpace_ListWithHeader_Throws()
  {
    var (_, _, placement) = CreateStackedLayer();
    var list = new CollectionView { Header = new Label() };

    var reserve = () => placement.ReserveSpace(list);

    reserve.Should().Throw<InvalidOperationException>();
  }

  [Fact]
  public void MoveWithLayer_Content_StartsBelowLayerAndMovesWithIt()
  {
    var (dispatcher, _, placement) = CreateStackedLayer();
    var content = new Grid { Margin = new Thickness(6, 0, 6, 4) };

    placement.MoveWithLayer(content);
    placement.FollowScroll(isAtTop: false, verticalDelta: 200);
    dispatcher.Tick(EnoughFrames);

    content.Margin.Should().Be(new Thickness(6, LayerHeight, 6, 4 - SearchHeight));
    content.TranslationY.Should().Be(-SearchHeight);
  }

  private static (ManualDispatcher Dispatcher, Grid Layer, TitleBarSearchPlacement Placement) CreateLayer()
  {
    var dispatcher = new ManualDispatcher();
    var searchRow = new VerticalStackLayout { new SearchBar() };
    var layer = new Grid { searchRow };
    ((IView)layer).Arrange(new Rect(0, 0, 320, LayerHeight));
    return (dispatcher, layer, new TitleBarSearchPlacement(searchRow, layer, dispatcher));
  }

  // A layer with the search slot first and a sort row under it that stays visible.
  private static (ManualDispatcher Dispatcher, VerticalStackLayout Layer, TitleBarSearchPlacement Placement) CreateStackedLayer()
  {
    var dispatcher = new ManualDispatcher();
    var searchBar = new SearchBar();
    var slot = new Grid { searchBar };
    var layer = new VerticalStackLayout { slot, new Grid() };
    ((IView)layer).Arrange(new Rect(0, 0, 320, LayerHeight));
    ((IView)slot).Arrange(new Rect(0, 0, 320, SearchHeight));
    return (dispatcher, layer, new TitleBarSearchPlacement(searchBar, slot, dispatcher, layer));
  }
}
