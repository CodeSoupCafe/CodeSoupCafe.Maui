using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class TitleBarSearchPlacementTests
{
  private const double TitleBarMinWidth = 600;

  [Fact]
  public void Place_WideWithTitleBarSlot_MovesSearchToTitleBar()
  {
    var searchBar = new SearchBar();
    var titleBarSlot = new Grid();
    var pageRowSlot = new Grid { searchBar };
    var placement = new TitleBarSearchPlacement(searchBar, titleBarSlot, pageRowSlot, TitleBarMinWidth);

    placement.Place(TitleBarMinWidth);

    searchBar.Parent.Should().BeSameAs(titleBarSlot);
    pageRowSlot.IsVisible.Should().BeFalse();
  }

  [Fact]
  public void Place_NarrowWithTitleBarSlot_KeepsSearchInPageRow()
  {
    var searchBar = new SearchBar();
    var titleBarSlot = new Grid { searchBar };
    var pageRowSlot = new Grid { IsVisible = false };
    var placement = new TitleBarSearchPlacement(searchBar, titleBarSlot, pageRowSlot, TitleBarMinWidth);

    placement.Place(TitleBarMinWidth - 1);

    searchBar.Parent.Should().BeSameAs(pageRowSlot);
    pageRowSlot.IsVisible.Should().BeTrue();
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
}
