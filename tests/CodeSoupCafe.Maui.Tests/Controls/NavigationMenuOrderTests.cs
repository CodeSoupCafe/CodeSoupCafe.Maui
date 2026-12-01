using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class NavigationMenuOrderTests
{
  private static NavigationLink Page(string title, bool isPinned = false, int pinOrder = 0) =>
    new() { Title = title, IsPinned = isPinned, PinOrder = pinOrder, CreateContent = () => new ContentView() };

  [Fact]
  public void NoPins_KeepsTheSourceOrder()
  {
    var voice = Page("Voice");
    var data = Page("Data");
    var about = Page("About");

    NavigationMenuOrder.Arrange([voice, data, about]).Should().Equal(voice, data, about);
  }

  [Fact]
  public void PinnedLinks_LeadByPinOrder()
  {
    var voice = Page("Voice");
    var data = Page("Data", isPinned: true, pinOrder: 2);
    var about = Page("About");
    var recording = Page("Recording", isPinned: true, pinOrder: 1);

    NavigationMenuOrder.Arrange([voice, data, about, recording]).Should().Equal(recording, data, voice, about);
  }

  [Fact]
  public void SamePinOrder_KeepsTheSourceOrder()
  {
    var voice = Page("Voice", isPinned: true);
    var data = Page("Data", isPinned: true);

    NavigationMenuOrder.Arrange([voice, data]).Should().Equal(voice, data);
  }

  [Fact]
  public void UnpinnedLinks_IgnorePinOrder()
  {
    var voice = Page("Voice", pinOrder: 9);
    var data = Page("Data", pinOrder: 1);

    NavigationMenuOrder.Arrange([voice, data]).Should().Equal(voice, data);
  }

  [Fact]
  public void NoLinks_GivesAnEmptyList()
  {
    NavigationMenuOrder.Arrange(null).Should().BeEmpty();
  }

  [Theory]
  [InlineData(nameof(NavigationLink.IsPinned), true)]
  [InlineData(nameof(NavigationLink.PinOrder), true)]
  [InlineData(nameof(NavigationLink.Title), false)]
  [InlineData(nameof(NavigationLink.IsSelected), false)]
  [InlineData(null, false)]
  public void OnlyPinChanges_ChangeTheOrder(string? propertyName, bool expected)
  {
    NavigationMenuOrder.ChangesOrder(propertyName).Should().Be(expected);
  }

  [Fact]
  public void Swipe_FollowsThePinnedOrder()
  {
    var voice = Page("Voice");
    var data = Page("Data");
    var about = Page("About", isPinned: true, pinOrder: 1);

    NavigationMenu.NeighborWithContent([voice, data, about], about, 1).Should().BeSameAs(voice);
    NavigationMenu.NeighborWithContent([voice, data, about], voice, -1).Should().BeSameAs(about);
  }

  [Fact]
  public void Strip_PutsTheTrailingLinksAfterThePinnedOrder()
  {
    var voice = Page("Voice");
    var about = Page("About", isPinned: true, pinOrder: 1);
    var device = new NavigationLink { Title = "Device" };
    var models = new NavigationLink { Title = "Models" };

    NavigationMenuStrip.LinksFor([voice, about], [device, models]).Should().Equal(about, voice, device, models);
  }

  [Fact]
  public void Strip_WithNoTrailingLinks_ShowsOnlyTheItems()
  {
    var voice = Page("Voice");

    NavigationMenuStrip.LinksFor([voice], null).Should().Equal(voice);
  }

  [Fact]
  public void Swipe_SkipsTheTrailingShortcuts()
  {
    var voice = Page("Voice");
    var device = new NavigationLink { Title = "Device" };

    NavigationMenu.NeighborWithContent(NavigationMenuStrip.LinksFor([voice], [device]), voice, 1).Should().BeSameAs(voice);
  }

  [Fact]
  public void Strip_MarksASelectedTrailingLink_AndClearsItOnTheNextSelection()
  {
    var voice = Page("Voice");
    var models = Page("Models");
    var strip = new NavigationMenuStrip { Items = [voice], TrailingItems = [models] };

    strip.SelectedItem = models;
    models.IsSelected.Should().BeTrue();
    voice.IsSelected.Should().BeFalse();

    strip.SelectedItem = voice;
    models.IsSelected.Should().BeFalse();
    voice.IsSelected.Should().BeTrue();
  }

  [Fact]
  public void WithParameter_KeepsThePin()
  {
    var about = Page("About", isPinned: true, pinOrder: 3);

    var copy = about.WithParameter("x");

    copy.IsPinned.Should().BeTrue();
    copy.PinOrder.Should().Be(3);
  }

  [Theory]
  [InlineData(true, NavigationMenuItemSize.Row, true)]
  [InlineData(true, NavigationMenuItemSize.Card, true)]
  [InlineData(true, NavigationMenuItemSize.Compact, false)]
  [InlineData(false, NavigationMenuItemSize.Row, false)]
  [InlineData(false, NavigationMenuItemSize.Card, false)]
  public void Pin_ShowsOnlyOnRowsAndCardsThatCanPin(bool canPin, NavigationMenuItemSize size, bool expected)
  {
    NavigationMenuItem.ShowsPin(canPin, size).Should().Be(expected);
  }

  [Theory]
  [InlineData(LinkIconStyle.HighlightIcon, NavigationMenuItem.HighlightIconStyleKey)]
  [InlineData(LinkIconStyle.NormalIcon, NavigationMenuItem.IconStyleKey)]
  [InlineData(LinkIconStyle.DisabledIcon, NavigationMenuItem.IconStyleKey)]
  [InlineData(null, NavigationMenuItem.IconStyleKey)]
  public void SvgIcon_UsesTheHighlightStyleOnlyForHighlightLinks(LinkIconStyle? iconStyle, string expected)
  {
    NavigationMenuItem.SvgStyleKeyFor(iconStyle).Should().Be(expected);
  }
}
