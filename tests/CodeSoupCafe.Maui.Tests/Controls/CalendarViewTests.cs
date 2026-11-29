using CodeSoupCafe.Maui.Controls;
using Plugin.Maui.Calendar.Enums;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class CalendarViewTests
{
  private static readonly TimeZoneInfo PlusFive = TimeZoneInfo.CreateCustomTimeZone("plus-five", TimeSpan.FromHours(5), "plus-five", "plus-five");

  // The package calendar needs a dispatcher when it is created.
  public CalendarViewTests() => InlineDispatcher.Install();

  [Fact]
  public void Group_PutsAnEventOnItsLocalDay()
  {
    var lateUtc = new CalendarEvent("a", "Late call", new DateTimeOffset(2026, 11, 22, 21, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 11, 22, 22, 0, 0, TimeSpan.Zero));

    var days = CalendarEventDays.Group([lateUtc], PlusFive);

    days.Keys.Should().Equal(new DateTime(2026, 11, 23));
  }

  [Fact]
  public void Group_ShowsAMultiDayEventOnEachDay_AndAMidnightEndOnTheDayBefore()
  {
    var trip = new CalendarEvent("t", "Trip", new DateTimeOffset(2026, 11, 20, 9, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 11, 23, 0, 0, 0, TimeSpan.Zero));

    var days = CalendarEventDays.Group([trip], TimeZoneInfo.Utc);

    days.Keys.Should().Equal(new DateTime(2026, 11, 20), new DateTime(2026, 11, 21), new DateTime(2026, 11, 22));
  }

  [Fact]
  public void Group_SortsADaysEventsByStart_AndAnAllDayEventIsOneDay()
  {
    var day = new DateTimeOffset(2026, 11, 22, 0, 0, 0, TimeSpan.Zero);
    CalendarEvent[] events = [new("2", "Lunch", day.AddHours(12), day.AddHours(13)), new("1", "Holiday", day), new("3", "Standup", day.AddHours(9), day.AddHours(9.25))];

    var days = CalendarEventDays.Group(events, TimeZoneInfo.Utc);

    days.Should().ContainSingle();
    days[new DateTime(2026, 11, 22)].Select(calendarEvent => calendarEvent.Id).Should().Equal("1", "3", "2");
    events[1].IsAllDay.Should().BeTrue();
    events[1].TimeRangeText.Should().BeEmpty();
  }

  [Theory]
  [InlineData(CalendarViewMode.Month, true, WeekLayout.Month)]
  [InlineData(CalendarViewMode.Week, true, WeekLayout.Week)]
  [InlineData(CalendarViewMode.Day, false, WeekLayout.Week)]
  public void ModeSettings_AreATable(CalendarViewMode mode, bool showsDayGrid, WeekLayout layout) =>
    CalendarModeSettings.For(mode).Should().Be(new CalendarModeSettings(showsDayGrid, layout));

  [Fact]
  public void View_GroupsTheEventsIntoThePackageCollection()
  {
    var today = DateTime.Today;
    var view = new CalendarView
    {
      Events = [new("a", "Review", new DateTimeOffset(today.AddHours(10)), new DateTimeOffset(today.AddHours(11)), Colors.Purple), new("b", "Release", new DateTimeOffset(today.AddDays(2).AddHours(9)))],
    };

    view.Calendar.Events.Keys.Should().BeEquivalentTo([today, today.AddDays(2)]);
    view.EventsOn(today).Select(calendarEvent => calendarEvent.Title).Should().Equal("Review");
  }

  [Fact]
  public void View_DayMode_HidesTheGrid_AndWeekModeUsesTheWeekLayout()
  {
    var view = new CalendarView { Mode = CalendarViewMode.Day };

    view.Calendar.IsVisible.Should().BeFalse();

    view.Mode = CalendarViewMode.Week;

    view.Calendar.IsVisible.Should().BeTrue();
    view.Calendar.CalendarLayout.Should().Be(WeekLayout.Week);
  }

  [Fact]
  public void View_SelectedDateIsSharedWithThePackageCalendar()
  {
    var day = new DateTime(2026, 11, 22);
    var view = new CalendarView { SelectedDate = day };

    view.Calendar.SelectedDate.Should().Be(day);

    view.Calendar.SelectedDate = day.AddDays(1);

    view.SelectedDate.Should().Be(day.AddDays(1));
  }
}
