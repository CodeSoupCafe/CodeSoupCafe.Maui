using CodeSoupCafe.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class MenuPlacementCalculatorTests
{
  private const double Gap = MenuPlacementCalculator.AnchorGap;
  private static readonly Size Menu = new(200, 150);

  [Fact]
  public void BelowAnchor_FitsBelow_OpensUnderTheAnchorWithRightEdgesLinedUp()
  {
    var anchor = new Rect(300, 100, 80, 40);

    var topLeft = MenuPlacementCalculator.BelowAnchor(anchor, Menu, new Size(400, 800));

    topLeft.Should().Be(new Point(380 - 200, 140 + Gap));
  }

  [Fact]
  public void BelowAnchor_AnchorAtTheRightEdge_MenuStaysInsideTheRightEdge()
  {
    var anchor = new Rect(360, 100, 40, 40);

    var topLeft = MenuPlacementCalculator.BelowAnchor(anchor, Menu, new Size(400, 800));

    topLeft.X.Should().Be(400 - 200);
    (topLeft.X + Menu.Width).Should().BeLessThanOrEqualTo(400);
  }

  [Fact]
  public void BelowAnchor_AnchorAtTheLeftEdge_MenuStaysInsideTheLeftEdge()
  {
    var anchor = new Rect(0, 100, 40, 40);

    var topLeft = MenuPlacementCalculator.BelowAnchor(anchor, Menu, new Size(400, 800));

    topLeft.X.Should().Be(0);
  }

  [Fact]
  public void BelowAnchor_NoRoomBelow_OpensAboveTheAnchorInsideTheBottomEdge()
  {
    var anchor = new Rect(360, 700, 40, 40);

    var topLeft = MenuPlacementCalculator.BelowAnchor(anchor, Menu, new Size(400, 800));

    topLeft.Y.Should().Be(700 - Gap - 150);
    (topLeft.Y + Menu.Height).Should().BeLessThanOrEqualTo(800);
  }

  [Fact]
  public void BelowAnchor_AnchorStartsAboveTheViewport_OpensUnderItsVisiblePart()
  {
    var anchor = new Rect(300, -500, 40, 1000);

    var topLeft = MenuPlacementCalculator.BelowAnchor(anchor, Menu, new Size(400, 800));

    topLeft.Y.Should().Be(500 + Gap);
  }

  [Fact]
  public void BelowAnchor_MenuWiderThanTheRoot_PinsToTheLeftEdge()
  {
    var topLeft = MenuPlacementCalculator.BelowAnchor(new Rect(100, 100, 40, 40), Menu, new Size(150, 800));

    topLeft.X.Should().Be(0);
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
  public void BelowAnchor_RootShrinksAfterRotation_MenuStaysInsideTheRoot()
  {
    var portrait = MenuPlacementCalculator.BelowAnchor(new Rect(360, 600, 40, 40), Menu, new Size(400, 800));
    var landscape = MenuPlacementCalculator.BelowAnchor(new Rect(760, 300, 40, 40), Menu, new Size(800, 400));

    portrait.Should().Be(new Point(200, 640 + Gap));
    landscape.Should().Be(new Point(600, 300 - Gap - 150));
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
