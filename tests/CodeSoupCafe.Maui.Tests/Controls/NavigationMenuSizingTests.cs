using CodeSoupCafe.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class NavigationMenuSizingTests
{
  [Theory]
  [InlineData(68, NavigationMenuItemSize.Compact)]
  [InlineData(95.9, NavigationMenuItemSize.Compact)]
  [InlineData(96, NavigationMenuItemSize.Row)]
  [InlineData(300, NavigationMenuItemSize.Row)]
  [InlineData(359.9, NavigationMenuItemSize.Row)]
  [InlineData(360, NavigationMenuItemSize.Card)]
  [InlineData(1200, NavigationMenuItemSize.Card)]
  public void ForWidth_PicksTheSizeFromTheWidthAlone(double width, NavigationMenuItemSize expected)
  {
    NavigationMenuSizing.ForWidth(width).Should().Be(expected);
  }

  [Theory]
  [InlineData(0)]
  [InlineData(-1)]
  public void ForWidth_UnmeasuredWidth_IsRow(double width)
  {
    NavigationMenuSizing.ForWidth(width).Should().Be(NavigationMenuItemSize.Row);
  }

  [Fact]
  public void ForWidth_UsesTheGivenThresholds()
  {
    NavigationMenuSizing.ForWidth(150, compactMaxWidth: 200, cardMinWidth: 500).Should().Be(NavigationMenuItemSize.Compact);
    NavigationMenuSizing.ForWidth(400, compactMaxWidth: 200, cardMinWidth: 500).Should().Be(NavigationMenuItemSize.Row);
    NavigationMenuSizing.ForWidth(500, compactMaxWidth: 200, cardMinWidth: 500).Should().Be(NavigationMenuItemSize.Card);
  }

  [Theory]
  [InlineData(NavigationMenuSizeMode.Compact, 1000, NavigationMenuItemSize.Compact)]
  [InlineData(NavigationMenuSizeMode.Row, 50, NavigationMenuItemSize.Row)]
  [InlineData(NavigationMenuSizeMode.Card, 50, NavigationMenuItemSize.Card)]
  [InlineData(NavigationMenuSizeMode.Auto, 50, NavigationMenuItemSize.Compact)]
  [InlineData(NavigationMenuSizeMode.Auto, 1000, NavigationMenuItemSize.Card)]
  public void Resolve_FixedModeWins_AutoMeasures(NavigationMenuSizeMode mode, double width, NavigationMenuItemSize expected)
  {
    NavigationMenuSizing.Resolve(mode, width, NavigationMenuSizing.DefaultCompactMaxWidth, NavigationMenuSizing.DefaultCardMinWidth).Should().Be(expected);
  }

  [Fact]
  public void IconSizeFor_CardIsLargerThanRowAndCompact()
  {
    NavigationMenuSizing.IconSizeFor(NavigationMenuItemSize.Card).Should().BeGreaterThan(NavigationMenuSizing.IconSizeFor(NavigationMenuItemSize.Row));
    NavigationMenuSizing.IconSizeFor(NavigationMenuItemSize.Compact).Should().Be(NavigationMenuSizing.IconSizeFor(NavigationMenuItemSize.Row));
  }

  [Theory]
  [InlineData(-1, 96)]
  [InlineData(280, 135)]
  [InlineData(360, 175)]
  [InlineData(399, 195)]
  [InlineData(400, 195)]
  [InlineData(420, 100)]
  [InlineData(640, 155)]
  [InlineData(1280, 178)]
  public void CardSideFor_GrowsWithTheWidth_BetweenMinAndMax(double width, double expected)
  {
    NavigationMenuSizing.CardSideFor(width, spacing: 4).Should().Be(expected);
  }

  [Theory]
  [InlineData(280, 2)]
  [InlineData(400, 2)]
  [InlineData(401, 4)]
  [InlineData(736, 4)]
  [InlineData(900, 5)]
  [InlineData(1280, 7)]
  public void CardsPerRowFor_IsTwoUntilFourFit_ThenAsManyAsFitAtTheMaximum(double width, double expected)
  {
    NavigationMenuSizing.CardsPerRowFor(width, spacing: 4).Should().Be(expected);
  }

  // Every row is full, short of the width by less than one unit per card. From four per row, no card passes the maximum.
  [Theory]
  [InlineData(280)]
  [InlineData(360)]
  [InlineData(399)]
  [InlineData(401)]
  [InlineData(411.43)]
  [InlineData(640)]
  [InlineData(880)]
  [InlineData(1280)]
  public void CardSideFor_FillsTheRow_WithRoomForRounding(double width)
  {
    var cardsPerRow = NavigationMenuSizing.CardsPerRowFor(width, spacing: 4);
    var rowWidth = cardsPerRow * (NavigationMenuSizing.CardSideFor(width, spacing: 4) + 4);
    rowWidth.Should().BeLessThanOrEqualTo(width - NavigationMenuSizing.RoundingSlack);
    rowWidth.Should().BeGreaterThan(width - NavigationMenuSizing.RoundingSlack - cardsPerRow);
    if (cardsPerRow >= NavigationMenuSizing.CardsPerRow)
    {
      NavigationMenuSizing.CardSideFor(width, spacing: 4).Should().BeLessThanOrEqualTo(NavigationMenuSizing.CardItemMaxSize);
    }
  }

  [Theory]
  [InlineData(96, 32)]
  [InlineData(156, 52)]
  [InlineData(180, 56)]
  public void CardIconSizeFor_GrowsWithTheCard_BetweenMinAndMax(double cardSide, double expected)
  {
    NavigationMenuSizing.CardIconSizeFor(cardSide).Should().Be(expected);
  }
}
