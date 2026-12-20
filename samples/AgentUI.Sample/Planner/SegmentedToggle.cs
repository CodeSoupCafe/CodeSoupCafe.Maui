namespace AgentUI.Sample.Planner;

using CodeSoupCafe.Maui.Controls;

/// <summary>A CardToggleView where one button is on at a time.</summary>
public static class SegmentedToggle
{
  public static CardToggleView Create(IReadOnlyList<(string? Icon, string Title, Action Chosen)> segments, int selectedIndex)
  {
    ArgumentNullException.ThrowIfNull(segments);
    var card = new CardToggleView { IsTextAlwaysShown = true, HorizontalOptions = LayoutOptions.Center };
    foreach (var (icon, title, chosen) in segments)
    {
      var button = new ToggleIconButton { Source = icon, Text = title };
      button.Command = new Command(() =>
      {
        foreach (var other in card.Buttons)
        {
          other.IsOn = ReferenceEquals(other, button);
        }

        chosen();
      });
      card.Buttons.Add(button);
    }

    card.Buttons[selectedIndex].IsOn = true;
    return card;
  }
}
