using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class NavigationMenuNeighborTests
{
  private static NavigationLink Action(string title) => new() { Title = title };

  private static NavigationLink Page(string title) => new() { Title = title, CreateContent = () => new ContentView() };

  [Fact]
  public void Next_SkipsLinksWithoutContent()
  {
    var calculate = Page("Calculate");
    var feedback = Action("Feedback");
    var about = Page("About");

    NavigationMenu.NeighborWithContent([calculate, feedback, about], calculate, 1).Should().BeSameAs(about);
  }

  [Fact]
  public void Previous_SkipsLinksWithoutContent()
  {
    var charts = Action("Charts");
    var calculate = Page("Calculate");
    var feedback = Action("Feedback");
    var about = Page("About");

    NavigationMenu.NeighborWithContent([charts, calculate, feedback, about], about, -1).Should().BeSameAs(calculate);
  }

  [Fact]
  public void AtTheEnd_StaysOnTheCurrentLink()
  {
    var calculate = Page("Calculate");
    var listing = Action("Listing");

    NavigationMenu.NeighborWithContent([calculate, listing], calculate, 1).Should().BeSameAs(calculate);
    NavigationMenu.NeighborWithContent([listing, calculate], calculate, -1).Should().BeSameAs(calculate);
  }

  [Fact]
  public void NoSelection_StartsFromTheEdge()
  {
    var charts = Action("Charts");
    var calculate = Page("Calculate");
    var about = Page("About");

    NavigationMenu.NeighborWithContent([charts, calculate, about], null, 1).Should().BeSameAs(calculate);
    NavigationMenu.NeighborWithContent([charts, calculate, about], null, -1).Should().BeSameAs(about);
  }

  [Fact]
  public void WithParameter_KeepsTheContent()
  {
    var link = Page("Calculate");

    link.WithParameter("item").CreateContent.Should().BeSameAs(link.CreateContent);
    link.WithParameter("item").HasContent.Should().BeTrue();
  }
}
