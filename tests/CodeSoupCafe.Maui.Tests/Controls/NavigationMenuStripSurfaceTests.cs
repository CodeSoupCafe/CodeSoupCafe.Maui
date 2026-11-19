using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class NavigationMenuStripSurfaceTests
{
  [Fact]
  public void NoParent_NoColor()
  {
    Behind(new Label()).Should().BeNull();
  }

  [Fact]
  public void NearestColoredAncestorWins()
  {
    var label = new Label();
    var inner = new Grid { BackgroundColor = Colors.Red, Children = { label } };
    _ = new ContentPage { BackgroundColor = Colors.Blue, Content = inner };

    Behind(label).Should().Be(Colors.Red);
  }

  [Fact]
  public void TransparentAncestorIsSkipped()
  {
    var label = new Label();
    var inner = new Grid { BackgroundColor = Colors.Transparent, Children = { label } };
    _ = new ContentPage { BackgroundColor = Colors.Blue, Content = inner };

    Behind(label).Should().Be(Colors.Blue);
  }

  [Fact]
  public void TranslucentAncestorIsSkipped()
  {
    var label = new Label();
    var inner = new Grid { BackgroundColor = Colors.Red.WithAlpha(0.5f), Children = { label } };
    _ = new ContentPage { BackgroundColor = Colors.Blue, Content = inner };

    Behind(label).Should().Be(Colors.Blue);
  }

  [Fact]
  public void SolidBrushBackgroundCounts()
  {
    var label = new Label();
    _ = new Grid { Background = new SolidColorBrush(Colors.Green), Children = { label } };

    Behind(label).Should().Be(Colors.Green);
  }

  [Fact]
  public void UncoloredChain_NoColor()
  {
    var label = new Label();
    _ = new ContentPage { Content = new Grid { Children = { label } } };

    Behind(label).Should().BeNull();
  }

  private static Color? Behind(Element element) => NavigationMenuStrip.SurfaceColorBehind(element);
}
