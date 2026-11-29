using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class NavigationContentCacheTests
{
  private static NavigationLink Page(string title, bool keepsContent = true) =>
    new() { Title = title, KeepsContent = keepsContent, CreateContent = () => new ContentView() };

  [Fact]
  public void KeptLink_IsBuiltOnce()
  {
    var cache = new NavigationContentCache();
    var voice = Page("Voice");

    var first = cache.ViewFor(voice);

    cache.ViewFor(voice).Should().BeSameAs(first);
    cache.KeptViewFor(voice).Should().BeSameAs(first);
  }

  [Fact]
  public void LinkThatDoesNotKeep_IsBuiltOnEachVisit()
  {
    var cache = new NavigationContentCache();
    var about = Page("About", keepsContent: false);

    var first = cache.ViewFor(about);

    cache.ViewFor(about).Should().NotBeSameAs(first);
    cache.KeptViewFor(about).Should().BeNull();
  }

  [Fact]
  public void LinkWithoutContent_HasNoView()
  {
    new NavigationContentCache().ViewFor(new NavigationLink { Title = "Listing" }).Should().BeNull();
  }

  [Fact]
  public void NewCreateContent_DropsTheKeptView()
  {
    var cache = new NavigationContentCache();
    var feedback = Page("Feedback");
    var first = cache.ViewFor(feedback);

    feedback.CreateContent = () => new ContentView();

    cache.KeptViewFor(feedback).Should().BeNull();
    cache.ViewFor(feedback).Should().NotBeSameAs(first);
  }

  [Fact]
  public void NextToBuild_SkipsBuiltLinksAndLinksThatDoNotKeep()
  {
    var cache = new NavigationContentCache();
    var voice = Page("Voice");
    var about = Page("About", keepsContent: false);
    var listing = new NavigationLink { Title = "Listing" };
    var memory = Page("Memory");
    NavigationLink[] items = [voice, about, listing, memory];

    cache.NextToBuild(items).Should().BeSameAs(voice);
    _ = cache.ViewFor(voice);
    cache.NextToBuild(items).Should().BeSameAs(memory);
    _ = cache.ViewFor(memory);
    cache.NextToBuild(items).Should().BeNull();
  }

  [Fact]
  public void KeepOnly_DropsLinksThatLeftTheMenu()
  {
    var cache = new NavigationContentCache();
    var voice = Page("Voice");
    var memory = Page("Memory");
    var voiceView = cache.ViewFor(voice);
    _ = cache.ViewFor(memory);

    cache.KeepOnly([voice]);

    cache.KeptViewFor(voice).Should().BeSameAs(voiceView);
    cache.KeptViewFor(memory).Should().BeNull();
  }

  [Fact]
  public void NextWithoutPlatformView_IsTheFirstKeptViewInMenuOrder()
  {
    var cache = new NavigationContentCache();
    var voice = Page("Voice");
    var memory = Page("Memory");
    var about = Page("About");
    _ = cache.ViewFor(memory);
    var voiceView = cache.ViewFor(voice);

    cache.NextWithoutPlatformView([voice, memory, about]).Should().BeSameAs(voiceView);
  }

  [Fact]
  public void NextWithoutPlatformView_IsNull_WhenNoViewIsKept()
  {
    var cache = new NavigationContentCache();
    var about = Page("About", keepsContent: false);
    _ = cache.ViewFor(about);

    cache.NextWithoutPlatformView([Page("Voice"), about]).Should().BeNull();
  }
}
