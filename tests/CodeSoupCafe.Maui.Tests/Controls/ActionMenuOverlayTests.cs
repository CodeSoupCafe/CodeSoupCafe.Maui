namespace CodeSoupCafe.Maui.Tests.Controls;

using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

/// <summary>Android draws a view's shadow also at opacity 0, so the hidden popover card must have no visible shadow.</summary>
public sealed class ActionMenuOverlayTests
{
  private static readonly Rect Bounds = new(0, 0, 400, 800);

  private readonly Shadow themeShadow = new() { Opacity = 0.15f };
  private readonly Grid root = [];
  private readonly ActionMenuOverlay overlay;
  private readonly Border card;

  public ActionMenuOverlayTests()
  {
    InlineDispatcher.Install();
    overlay = new ActionMenuOverlay();
    card = overlay.Children.OfType<Border>().Single();
    card.Style = new Style(typeof(Border)) { Setters = { new Setter { Property = VisualElement.ShadowProperty, Value = themeShadow } } };
    root.Add(overlay);
  }

  [Fact]
  public void Closed_card_draws_no_shadow()
  {
    card.Opacity.Should().Be(0);
    card.Shadow.Opacity.Should().Be(0);
  }

  [Fact]
  public void Style_shadow_shows_only_while_the_menu_is_open()
  {
    var anchor = new Button();
    root.Add(anchor);
    root.Frame = Bounds;

    overlay.OpenMessage(anchor, "Hello");
    card.Shadow.Opacity.Should().Be(0, "the card is not placed yet");

    // With no handlers nothing measures, so the test sets the card size and asks for the placement.
    card.Frame = new Rect(0, 0, 200, 100);
    overlay.MoveTo(Point.Zero);
    card.Opacity.Should().Be(1);
    card.Shadow.Should().BeSameAs(themeShadow);

    overlay.Close();
    card.Opacity.Should().Be(0);
    card.Shadow.Opacity.Should().Be(0);
  }
}
