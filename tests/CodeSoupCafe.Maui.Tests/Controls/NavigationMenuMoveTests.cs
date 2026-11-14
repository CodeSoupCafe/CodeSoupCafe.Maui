using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class NavigationMenuMoveTests
{
  [Fact]
  public void CardToStrip_StartsScaledUpAndCenteredOnTheCard()
  {
    var card = new Rect(100, 300, 120, 120);
    var stripItem = new Rect(20, 10, 60, 60);

    var (translationX, translationY, scale) = NavigationMenu.MoveFrom(card, stripItem);

    scale.Should().Be(2);
    (stripItem.X + translationX).Should().Be(100);
    (stripItem.Y + translationY).Should().Be(300);
  }

  [Fact]
  public void StripToCard_StartsScaledDownAndCenteredOnTheStripItem()
  {
    var stripItem = new Rect(20, 10, 60, 60);
    var card = new Rect(100, 300, 120, 120);

    var (translationX, translationY, scale) = NavigationMenu.MoveFrom(stripItem, card);

    scale.Should().Be(0.5);
    (card.X + translationX).Should().Be(20);
    (card.Y + translationY).Should().Be(10);
  }

  [Fact]
  public void WideRow_KeepsTheShapeAndCentersOnTheRow()
  {
    var row = new Rect(0, 200, 300, 60);
    var stripItem = new Rect(20, 10, 60, 60);

    var (translationX, translationY, scale) = NavigationMenu.MoveFrom(row, stripItem);

    scale.Should().Be(1);
    (stripItem.X + translationX).Should().Be(120);
    (stripItem.Y + translationY).Should().Be(200);
  }

  [Fact]
  public void UnsizedTarget_DoesNotMove()
  {
    NavigationMenu.MoveFrom(new Rect(0, 0, 100, 100), new Rect(0, 0, -1, -1)).Should().Be((0d, 0d, 1d));
  }
}
