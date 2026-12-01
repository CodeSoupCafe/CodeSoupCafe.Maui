using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class CardToggleViewTests
{
  private static Grid Row(CardToggleView card) => (Grid)card.Content;

  [Fact]
  public void OneButton_NoDivider()
  {
    var button = new ToggleIconButton();
    var card = new CardToggleView { Buttons = { button } };

    Row(card).Children.Should().Equal(button);
  }

  [Fact]
  public void ThreeButtons_DividerBetweenEachPair()
  {
    var first = new ToggleIconButton();
    var second = new ToggleIconButton();
    var third = new ToggleIconButton();
    var card = new CardToggleView { Buttons = { first, second, third } };

    var children = Row(card).Children;
    children.Should().HaveCount(5);
    children[0].Should().BeSameAs(first);
    children[1].Should().BeOfType<BoxView>();
    children[2].Should().BeSameAs(second);
    children[3].Should().BeOfType<BoxView>();
    children[4].Should().BeSameAs(third);
    Row(card).ColumnDefinitions.Should().HaveCount(5);
  }

  // Each probe title adds 50 to its button: padding 21 + icon 24 + spacing 6 + label 41 - icon-only 42.
  private sealed class TitledButton : ToggleIconButton
  {
    public TitledButton()
    {
      Text = "Title";
      MinimumWidthRequest = 42;
    }

    protected override double MeasureLabelWidth() => 41;
  }

  private static void SetWidth(View view, double width) => ((IView)view).Arrange(new Rect(0, 0, width, 40));

  [Fact]
  public void NoRoomView_IconsOnly()
  {
    var button = new TitledButton();
    _ = new CardToggleView { Buttons = { button } };

    button.IsTextShown.Should().BeFalse();
  }

  [Fact]
  public void RoomFitsTitles_TitlesShow()
  {
    var first = new TitledButton();
    var second = new TitledButton();
    var room = new Grid();
    _ = new CardToggleView { Buttons = { first, second }, RoomView = room };

    SetWidth(room, 100 + CardToggleView.ShowTextMargin + 1);

    first.IsTextShown.Should().BeTrue();
    second.IsTextShown.Should().BeTrue();
  }

  [Fact]
  public void RoomTooNarrow_IconsOnly()
  {
    var button = new TitledButton();
    var room = new Grid();
    _ = new CardToggleView { Buttons = { button }, RoomView = room };

    SetWidth(room, 50);

    button.IsTextShown.Should().BeFalse();
  }

  [Fact]
  public void TitlesShown_RoomShrinksToItsMinimum_IconsOnly()
  {
    var button = new TitledButton();
    var room = new Grid { new Label() };
    _ = new CardToggleView { Buttons = { button }, RoomView = room, RoomMinimumWidth = 200 };
    SetWidth(room, 300);
    button.IsTextShown.Should().BeTrue();

    SetWidth(room, 250);
    button.IsTextShown.Should().BeTrue();

    SetWidth(room, 200);
    button.IsTextShown.Should().BeFalse();
  }

  [Fact]
  public void TitlesShown_RowOverflows_IconsOnly()
  {
    var button = new TitledButton();
    var room = new Grid();
    _ = new CardToggleView { Buttons = { button }, RoomView = room };
    SetWidth(room, 100);
    button.IsTextShown.Should().BeTrue();

    SetWidth(room, 0);

    button.IsTextShown.Should().BeFalse();
  }

  [Fact]
  public void EmptyRoomLayout_KeepsNoMinimum()
  {
    var button = new TitledButton();
    var room = new Grid();
    _ = new CardToggleView { Buttons = { button }, RoomView = room, RoomMinimumWidth = 200 };

    SetWidth(room, 100);

    button.IsTextShown.Should().BeTrue();
  }

  [Fact]
  public void ContentMovesIntoTheRoom_MinimumApplies()
  {
    var button = new TitledButton();
    var room = new Grid();
    _ = new CardToggleView { Buttons = { button }, RoomView = room, RoomMinimumWidth = 200 };
    SetWidth(room, 100);
    button.IsTextShown.Should().BeTrue();

    room.Add(new Label());

    button.IsTextShown.Should().BeFalse();
  }

  [Fact]
  public void ButtonsWithoutText_NeverShowTitles()
  {
    var button = new ToggleIconButton();
    var room = new Grid();
    _ = new CardToggleView { Buttons = { button }, RoomView = room };

    SetWidth(room, 500);

    button.IsTextShown.Should().BeFalse();
  }

  [Fact]
  public void TextAlwaysShown_NoRoomView_TitlesShow()
  {
    var button = new TitledButton();
    _ = new CardToggleView { Buttons = { button }, IsTextAlwaysShown = true };

    button.IsTextShown.Should().BeTrue();
  }

  [Fact]
  public void TextAlwaysShown_RoomTooNarrow_TitlesStay()
  {
    var button = new TitledButton();
    var room = new Grid();
    _ = new CardToggleView { Buttons = { button }, RoomView = room, IsTextAlwaysShown = true };

    SetWidth(room, 0);

    button.IsTextShown.Should().BeTrue();
  }

  [Fact]
  public void TextAlwaysShown_ButtonsWithoutText_NoTitles()
  {
    var button = new ToggleIconButton();
    _ = new CardToggleView { Buttons = { button }, IsTextAlwaysShown = true };

    button.IsTextShown.Should().BeFalse();
  }

  [Fact]
  public void TextShownOnlyWhenOn_OnlyTheOnButtonShowsItsTitle()
  {
    var first = new TitledButton();
    var second = new TitledButton { IsOn = true };
    var third = new TitledButton();
    _ = new CardToggleView { Buttons = { first, second, third }, IsTextShownOnlyWhenOn = true };

    first.IsTextShown.Should().BeFalse();
    second.IsTextShown.Should().BeTrue();
    third.IsTextShown.Should().BeFalse();
  }

  [Fact]
  public void TextShownOnlyWhenOn_OnMoves_TitleFollows()
  {
    var first = new TitledButton { IsOn = true };
    var second = new TitledButton();
    _ = new CardToggleView { Buttons = { first, second }, IsTextShownOnlyWhenOn = true };

    first.IsOn = false;
    second.IsOn = true;

    first.IsTextShown.Should().BeFalse();
    second.IsTextShown.Should().BeTrue();
  }

  [Fact]
  public void TextShownOnlyWhenOn_RoomTooNarrow_OnTitleStays()
  {
    var button = new TitledButton { IsOn = true };
    var room = new Grid();
    _ = new CardToggleView { Buttons = { button }, RoomView = room, IsTextShownOnlyWhenOn = true };

    SetWidth(room, 0);

    button.IsTextShown.Should().BeTrue();
  }

  [Fact]
  public void TextShownOnlyWhenOn_ButtonWithoutText_NoTitle()
  {
    var button = new ToggleIconButton { IsOn = true };
    _ = new CardToggleView { Buttons = { button }, IsTextShownOnlyWhenOn = true };

    button.IsTextShown.Should().BeFalse();
  }

  [Fact]
  public void TextShownOnlyWhenOn_ButtonRemoved_NoLongerFollowed()
  {
    var button = new TitledButton();
    var card = new CardToggleView { Buttons = { button }, IsTextShownOnlyWhenOn = true };
    card.Buttons.Clear();

    button.IsOn = true;

    button.IsTextShown.Should().BeFalse();
  }

  [Fact]
  public void TextShownOnlyWhenOn_TurnedOff_RoomDecidesAgain()
  {
    var first = new TitledButton { IsOn = true };
    var second = new TitledButton();
    var room = new Grid();
    var card = new CardToggleView { Buttons = { first, second }, RoomView = room, IsTextShownOnlyWhenOn = true };
    SetWidth(room, 60);

    card.IsTextShownOnlyWhenOn = false;

    first.IsTextShown.Should().BeFalse();
    second.IsTextShown.Should().BeFalse();
  }

  [Fact]
  public void TextAlwaysShown_WinsOverTextShownOnlyWhenOn()
  {
    var button = new TitledButton();
    _ = new CardToggleView { Buttons = { button }, IsTextShownOnlyWhenOn = true, IsTextAlwaysShown = true };

    button.IsTextShown.Should().BeTrue();
  }

  [Fact]
  public void ButtonsInheritTheCardBindingContext()
  {
    var button = new ToggleIconButton();
    var card = new CardToggleView { Buttons = { button } };
    var model = new object();

    card.BindingContext = model;

    button.BindingContext.Should().BeSameAs(model);
  }
}
