using CodeSoupCafe.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class MenuPlacementCalculatorTests
{
  private const double Gap = MenuPlacementCalculator.AnchorGap;
  private static readonly Size Menu = new(200, 150);

  [Fact]
  public void BesideAnchor_RoomOnTheRight_MenuTopLeftMeetsTheAnchorTopRight()
  {
    var anchor = new Rect(100, 100, 40, 40);

    var topLeft = MenuPlacementCalculator.BesideAnchor(anchor, Menu, new Size(400, 800));

    topLeft.Should().Be(new Point(140, 100));
  }

  [Fact]
  public void BesideAnchor_NoRoomOnTheRight_MenuTopRightMeetsTheAnchorTopLeft()
  {
    var anchor = new Rect(300, 100, 40, 40);

    var topLeft = MenuPlacementCalculator.BesideAnchor(anchor, Menu, new Size(400, 800));

    topLeft.Should().Be(new Point(300 - 200, 100));
  }

  [Fact]
  public void BesideAnchor_NoRoomBelow_SlidesUpOnlyAsFarAsItMust()
  {
    var anchor = new Rect(100, 700, 40, 40);

    var topLeft = MenuPlacementCalculator.BesideAnchor(anchor, Menu, new Size(400, 800));

    topLeft.Should().Be(new Point(140, 800 - 150));
  }

  [Fact]
  public void BesideAnchor_RightAndBottomEdges_NeverCoversTheAnchor()
  {
    var anchor = new Rect(300, 700, 40, 40);

    var topLeft = MenuPlacementCalculator.BesideAnchor(anchor, Menu, new Size(400, 800));

    new Rect(topLeft, Menu).IntersectsWith(anchor).Should().BeFalse();
  }

  [Fact]
  public void BesideAnchor_NoRoomOnEitherSide_OpensBelowTheAnchor()
  {
    var anchor = new Rect(120, 100, 160, 40);

    var topLeft = MenuPlacementCalculator.BesideAnchor(anchor, Menu, new Size(400, 800));

    topLeft.Should().Be(new Point(120, 140 + Gap));
  }

  [Fact]
  public void BesideAnchor_NoRoomOnEitherSideOrBelow_OpensAboveTheAnchor()
  {
    var anchor = new Rect(120, 700, 160, 40);

    var topLeft = MenuPlacementCalculator.BesideAnchor(anchor, Menu, new Size(400, 800));

    topLeft.Should().Be(new Point(120, 700 - Gap - 150));
  }

  [Fact]
  public void BesideAnchor_AnchorStartsAboveTheViewport_LinesUpWithItsVisibleTop()
  {
    var anchor = new Rect(100, -500, 40, 1000);

    var topLeft = MenuPlacementCalculator.BesideAnchor(anchor, Menu, new Size(400, 800));

    topLeft.Y.Should().Be(0);
  }

  [Fact]
  public void BesideAnchor_MenuWiderThanTheRoot_PinsToTheLeftEdge()
  {
    var topLeft = MenuPlacementCalculator.BesideAnchor(new Rect(100, 100, 40, 40), Menu, new Size(150, 800));

    topLeft.X.Should().Be(0);
  }

  [Fact]
  public void BesideAnchor_Rotation_KeepsTheMenuBesideTheAnchorAndInsideTheRoot()
  {
    var portrait = MenuPlacementCalculator.BesideAnchor(new Rect(360, 600, 40, 40), Menu, new Size(400, 800));
    var landscape = MenuPlacementCalculator.BesideAnchor(new Rect(760, 300, 40, 40), Menu, new Size(800, 400));

    portrait.Should().Be(new Point(360 - 200, 600));
    landscape.Should().Be(new Point(760 - 200, 400 - 150));
  }

  [Fact]
  public void AtTouch_NearRightEdge_ClampsInsideTheRoot()
  {
    var topLeft = MenuPlacementCalculator.AtTouch(new Point(390, 100), Menu, new Size(400, 800));

    topLeft.X.Should().Be(400 - 200);
    topLeft.Y.Should().Be(100 + Gap);
  }

  [Fact]
  public void AtTouch_TouchBelowTheViewport_IsPulledOnScreen()
  {
    var topLeft = MenuPlacementCalculator.AtTouch(new Point(10, 5000), Menu, new Size(400, 800));

    topLeft.Y.Should().BeInRange(0, 800 - 150);
  }

  [Fact]
  public void TopFor_MenuTallerThanTheRoot_PinsToTheTop()
  {
    MenuPlacementCalculator.TopFor(100, 140, 900, 800).Should().Be(0);
  }

  [Fact]
  public void SlideTop_MenuTallerThanTheRoot_PinsToTheTop()
  {
    MenuPlacementCalculator.SlideTop(100, 900, 800).Should().Be(0);
  }

  [Fact]
  public void CappedHeight_FourRows_ShowsEveryRow()
  {
    MenuPlacementCalculator.CappedHeight(4 * 50 + 10, 4, 10, 800).Should().Be(210);
  }

  [Fact]
  public void CappedHeight_TwelveRows_StopsAtFourAndAHalfRows()
  {
    MenuPlacementCalculator.CappedHeight(12 * 50 + 10, 12, 10, 800).Should().Be(10 + 4.5 * 50);
  }

  [Fact]
  public void CappedHeight_MessageWithNoRows_KeepsTheMeasuredHeight()
  {
    MenuPlacementCalculator.CappedHeight(130, 0, 10, 800).Should().Be(130);
  }

  [Fact]
  public void CappedHeight_MessageWithNoMeasuredLimit_StopsAtTheRoot()
  {
    MenuPlacementCalculator.CappedHeight(double.PositiveInfinity, 0, 10, 800).Should().Be(800);
  }

  [Fact]
  public void CappedHeight_ShortRoot_NeverTallerThanTheRoot()
  {
    MenuPlacementCalculator.CappedHeight(12 * 50 + 10, 12, 10, 150).Should().Be(150);
  }

  [Fact]
  public void AtTouch_RootNarrowsAfterResize_MenuMovesLeftToStayInside()
  {
    var wide = MenuPlacementCalculator.AtTouch(new Point(500, 100), Menu, new Size(1000, 800));
    var narrow = MenuPlacementCalculator.AtTouch(new Point(500, 100), Menu, new Size(600, 800));

    wide.X.Should().Be(500);
    narrow.X.Should().Be(600 - 200);
  }
}
