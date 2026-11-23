namespace AgentUI.Sample.Library;

using System.Globalization;
using System.Text.Json.Nodes;
using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;
using CodeSoupCafe.Maui.Controls;

/// <summary>CalendarView: the month, the week, and one day's events; event and day taps; the shown range for loading events.</summary>
public sealed class CalendarPage : ShowcasePage
{
  private readonly CalendarView calendar = new() { Events = SampleCalendar.Events(), SelectedDate = DateTime.Today };
  private readonly Label selected = new();
  private readonly Label tapped = new();
  private readonly Label range = new();

  public CalendarPage()
    : base(SampleStrings.CalendarPageTitle)
  {
    tapped.Text = SampleStrings.NothingTapped;
    range.Text = SampleStrings.RangeUnknown;
    ShowSelected();
    calendar.PropertyChanged += (_, e) =>
    {
      if (e.PropertyName == nameof(CalendarView.SelectedDate))
      {
        ShowSelected();
      }
    };
    calendar.EventTapped += (_, calendarEvent) => tapped.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.EventTappedFormat, calendarEvent.Title, calendarEvent.TimeRangeText);
    calendar.DayTapped += (_, e) => tapped.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.DayTappedFormat, e.Start);
    calendar.ShownRangeChanged += (_, e) => range.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.RangeFormat, e.Start, e.End);

    var modes = Wrap(
      Action(SampleStrings.MonthButton, () => calendar.Mode = CalendarViewMode.Month),
      Action(SampleStrings.WeekButton, () => calendar.Mode = CalendarViewMode.Week),
      Action(SampleStrings.DayButton, () => calendar.Mode = CalendarViewMode.Day),
      Action(SampleStrings.TodayButton, () => { calendar.SelectedDate = DateTime.Today; calendar.ShownDate = DateTime.Today; }));

    var layout = new Grid
    {
      Padding = 12,
      RowSpacing = 8,
      RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)],
    };
    layout.Add(new Label { Text = SampleStrings.CalendarPageDescription, FontSize = 13 }, 0, 0);
    layout.Add(modes, 0, 1);
    layout.Add(new VerticalStackLayout { Spacing = 2, Children = { selected, tapped, range } }, 0, 2);
    layout.Add(calendar, 0, 3);
    SetBody(layout);
  }

  private void ShowSelected() =>
    selected.Text = calendar.SelectedDate is { } day ? string.Format(CultureInfo.CurrentCulture, SampleStrings.SelectedDayFormat, day) : SampleStrings.NothingSelected;
}

/// <summary>Sample events around today, for the calendar page and the A2UI Calendar. The titles are sample data, like the stream text.</summary>
public static class SampleCalendar
{
  private const string DateTimeFormat = "O";

  public static IReadOnlyList<CalendarEvent> Events()
  {
    var today = new DateTimeOffset(DateTime.Today);
    return
    [
      new("standup", "Standup", today.AddHours(9), today.AddHours(9.25), Colors.SteelBlue),
      new("review", "Design review", today.AddHours(11), today.AddHours(12), Colors.MediumPurple),
      new("lunch", "Lunch with Ada", today.AddHours(12.5), today.AddHours(13.5), Colors.SeaGreen),
      new("release", "Release day", today.AddDays(2)),
      new("workshop", "Workshop", today.AddDays(3).AddHours(14), today.AddDays(3).AddHours(17), Colors.DarkOrange),
      new("trip", "Trip to Lisbon", today.AddDays(6).AddHours(8), today.AddDays(9), Colors.IndianRed),
      new("retro", "Retro", today.AddDays(-2).AddHours(15), today.AddDays(-2).AddHours(16), Colors.SlateGray),
    ];
  }

  /// <summary>The events as the A2UI Calendar reads them: ISO 8601 times with an offset and hex colors.</summary>
  public static JsonArray EventsJson() => new([.. Events().Select(calendarEvent =>
  {
    var item = new JsonObject
    {
      ["id"] = calendarEvent.Id,
      ["title"] = calendarEvent.Title,
      ["start"] = calendarEvent.Start.ToString(DateTimeFormat, CultureInfo.InvariantCulture),
    };
    if (calendarEvent.End is { } end)
    {
      item["end"] = end.ToString(DateTimeFormat, CultureInfo.InvariantCulture);
    }

    if (calendarEvent.Color is { } color)
    {
      item["color"] = color.ToArgbHex();
    }

    return (JsonNode)item;
  })]);
}
