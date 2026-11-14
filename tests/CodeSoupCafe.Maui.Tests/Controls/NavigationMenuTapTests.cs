using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class NavigationMenuTapTests
{
  private static NavigationLink Action(string title) => new() { Title = title };

  private static NavigationLink Page(string title) => new() { Title = title, CreateContent = () => new ContentView() };

  [Fact]
  public void LinkWithContent_InPlace_Selects()
  {
    NavigationMenu.ActionForTap(Page("Voice"), null, showsContentInPlace: true).Should().Be(NavigationMenuTapAction.Select);
  }

  [Fact]
  public void SelectedLinkTappedAgain_InPlace_Expands()
  {
    var voice = Page("Voice");

    NavigationMenu.ActionForTap(voice, voice, showsContentInPlace: true).Should().Be(NavigationMenuTapAction.Expand);
  }

  [Fact]
  public void SelectedLinkTappedAgain_CannotExpand_DoesNothing()
  {
    var voice = Page("Voice");

    NavigationMenu.ActionForTap(voice, voice, showsContentInPlace: true, canExpand: false).Should().Be(NavigationMenuTapAction.None);
  }

  [Fact]
  public void OtherLink_CannotExpand_StillSelects()
  {
    NavigationMenu.ActionForTap(Page("Data"), Page("Voice"), showsContentInPlace: true, canExpand: false).Should().Be(NavigationMenuTapAction.Select);
  }

  [Fact]
  public void OtherLinkWhileCollapsed_InPlace_Selects()
  {
    NavigationMenu.ActionForTap(Page("Data"), Page("Voice"), showsContentInPlace: true).Should().Be(NavigationMenuTapAction.Select);
  }

  [Fact]
  public void LinkWithContent_NotInPlace_RequestsContent()
  {
    NavigationMenu.ActionForTap(Page("Voice"), null, showsContentInPlace: false).Should().Be(NavigationMenuTapAction.RequestContent);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void LinkWithoutContent_DoesNothing(bool showsContentInPlace)
  {
    NavigationMenu.ActionForTap(Action("Feedback"), null, showsContentInPlace).Should().Be(NavigationMenuTapAction.None);
  }

  [Theory]
  [InlineData(92, -92)]
  [InlineData(0, 0)]
  [InlineData(-1, 0)]
  public void HeaderShift_IsTheFullHeaderHeightUp(double headerHeight, double expected)
  {
    NavigationMenu.HeaderShiftFor(headerHeight).Should().Be(expected);
  }
}
