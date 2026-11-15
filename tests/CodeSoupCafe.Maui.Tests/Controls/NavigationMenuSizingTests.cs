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
  [InlineData(280, 136)]
  [InlineData(360, 176)]
  [InlineData(399, 195.5)]
  [InlineData(400, 96)]
  [InlineData(420, 101)]
  [InlineData(640, 156)]
  [InlineData(1280, 180)]
  public void CardSideFor_GrowsWithTheWidth_BetweenMinAndMax(double width, double expected)
  {
    NavigationMenuSizing.CardSideFor(width, spacing: 4).Should().Be(expected);
  }

  [Theory]
  [InlineData(280, 2)]
  [InlineData(399, 2)]
  [InlineData(400, 4)]
  [InlineData(1280, 4)]
  public void CardsPerRowFor_IsTwoUntilFourFit(double width, double expected)
  {
    NavigationMenuSizing.CardsPerRowFor(width, spacing: 4).Should().Be(expected);
  }

  // Every row is full: the cards and their margins add up to the width.
  [Theory]
  [InlineData(280)]
  [InlineData(360)]
  [InlineData(399)]
  [InlineData(400)]
  [InlineData(640)]
  public void CardSideFor_FillsTheRow_BelowTheMaximum(double width)
  {
    var cardsPerRow = NavigationMenuSizing.CardsPerRowFor(width, spacing: 4);
    (NavigationMenuSizing.CardSideFor(width, spacing: 4) + 4).Should().BeApproximately(width / cardsPerRow, 0.001);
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
