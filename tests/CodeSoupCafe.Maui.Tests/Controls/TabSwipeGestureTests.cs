using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class TabSwipeGestureTests
{
  [Fact]
  public void DirectionOf_LongDragToTheLeft_IsLeft()
  {
    TabSwipeGesture.DirectionOf(-TabSwipeGesture.MinimumDistance - 1, 10).Should().Be(SwipeDirection.Left);
  }

  [Fact]
  public void DirectionOf_LongDragToTheRight_IsRight()
  {
    TabSwipeGesture.DirectionOf(TabSwipeGesture.MinimumDistance + 1, -10).Should().Be(SwipeDirection.Right);
  }

  [Fact]
  public void DirectionOf_ShortDrag_IsNoSwipe()
  {
    TabSwipeGesture.DirectionOf(TabSwipeGesture.MinimumDistance - 1, 0).Should().BeNull();
  }

  [Fact]
  public void DirectionOf_DiagonalDrag_IsNoSwipe()
  {
    TabSwipeGesture.DirectionOf(TabSwipeGesture.MinimumDistance * 2, TabSwipeGesture.MinimumDistance * 1.5).Should().BeNull();
  }

  [Fact]
  public void DirectionOf_VerticalScroll_IsNoSwipe()
  {
    TabSwipeGesture.DirectionOf(5, -400).Should().BeNull();
  }
}
