using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class NavigationLinkTests
{
  [Fact]
  public void WithParameter_KeepsEverythingButTheParameter()
  {
    var command = new Command(() => { });
    Func<View> createIcon = () => new ContentView();
    var row = new NavigationLink("csc-icon:share_round_line_icon.svg", "Share", command, automationId: "share") { Icon = "glyph", IconStyle = LinkIconStyle.HighlightIcon, CreateIcon = createIcon };

    var copy = row.WithParameter("item");

    copy.Should().NotBeSameAs(row);
    copy.Title.Should().Be("Share");
    copy.IconSource.Should().Be(row.IconSource);
    copy.CreateIcon.Should().BeSameAs(createIcon);
    copy.Icon.Should().Be("glyph");
    copy.IconStyle.Should().Be(LinkIconStyle.HighlightIcon);
    copy.Command.Should().BeSameAs(command);
    copy.AutomationId.Should().Be("share");
    copy.CommandParameter.Should().Be("item");
    row.CommandParameter.Should().BeNull();
  }

  [Fact]
  public void Run_PassesTheParameterToTheCommand()
  {
    object? seen = null;
    var link = new NavigationLink(null, "Zone", new Command<string>(parameter => seen = parameter), "arm");

    link.Run();

    seen.Should().Be("arm");
  }

  [Fact]
  public void Run_DoesNothingWhenTheCommandCannotExecute()
  {
    var ran = false;
    var link = new NavigationLink(null, "Zone", new Command(() => ran = true, () => false));

    link.CanRun().Should().BeFalse();
    link.Run();

    ran.Should().BeFalse();
  }

  [Fact]
  public void IsSelected_RaisesPropertyChanged()
  {
    var link = new NavigationLink { Title = "Move" };
    var changed = new List<string?>();
    link.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

    link.IsSelected = true;

    changed.Should().Contain(nameof(NavigationLink.IsSelected));
  }

  [Fact]
  public void Children_SetHasChildren_AndRaiseItsChange()
  {
    var link = new NavigationLink { Title = "Mode" };
    var changed = new List<string?>();
    link.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

    link.HasChildren.Should().BeFalse();
    link.Children = [new NavigationLink { Title = "Fast" }];

    link.HasChildren.Should().BeTrue();
    changed.Should().Contain(nameof(NavigationLink.HasChildren));
  }

  [Fact]
  public void HasChildren_IsFalseForAnEmptyList() =>
      new NavigationLink { Children = [] }.HasChildren.Should().BeFalse();

  [Fact]
  public void WithParameter_KeepsTheChildren()
  {
    IReadOnlyList<NavigationLink> children = [new NavigationLink { Title = "Fast" }];
    var row = new NavigationLink { Title = "Mode", Children = children };

    row.WithParameter("item").Children.Should().BeSameAs(children);
  }
}
