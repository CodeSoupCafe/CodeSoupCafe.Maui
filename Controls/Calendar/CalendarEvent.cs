namespace CodeSoupCafe.Maui.Controls;

using System.Globalization;
using Plugin.Maui.Calendar.Enums;

/// <summary>One calendar event. An event with no End is all day on the day of Start.</summary>
public sealed record CalendarEvent(string Id, string Title, DateTimeOffset Start, DateTimeOffset? End = null, Color? Color = null, string? Description = null)
{
  private const string TimeRangeFormat = "{0:t} – {1:t}";

  public bool IsAllDay => End is null;

  /// <summary>The start and end in local time, or empty for an all-day event.</summary>
  public string TimeRangeText => End is { } end
    ? string.Format(CultureInfo.CurrentCulture, TimeRangeFormat, Start.ToLocalTime().DateTime, end.ToLocalTime().DateTime)
    : string.Empty;
}

/// <summary>What the calendar shows. A table maps each mode to its settings.</summary>
public enum CalendarViewMode
{
  /// <summary>The full month, with the selected day's events under it.</summary>
  Month = 0,

  /// <summary>One week, with the selected day's events under it.</summary>
  Week = 1,

  /// <summary>The event list of one day, with buttons to the day before and after.</summary>
  Day = 2,
}

/// <summary>The settings of one mode: whether the day grid shows, and its layout.</summary>
public readonly record struct CalendarModeSettings(bool ShowsDayGrid, WeekLayout Layout)
{
  private static readonly IReadOnlyDictionary<CalendarViewMode, CalendarModeSettings> ByMode = new Dictionary<CalendarViewMode, CalendarModeSettings>
  {
    [CalendarViewMode.Month] = new(ShowsDayGrid: true, WeekLayout.Month),
    [CalendarViewMode.Week] = new(ShowsDayGrid: true, WeekLayout.Week),
    [CalendarViewMode.Day] = new(ShowsDayGrid: false, WeekLayout.Week),
  };

  public static CalendarModeSettings For(CalendarViewMode mode) =>
    ByMode.TryGetValue(mode, out var settings) ? settings : throw new ArgumentOutOfRangeException(nameof(mode), mode, "The calendar has no such mode.");
}

/// <summary>Events by the local day they show on. An event that spans days shows on each of them.</summary>
public static class CalendarEventDays
{
  public static IReadOnlyDictionary<DateTime, IReadOnlyList<CalendarEvent>> Group(IEnumerable<CalendarEvent> events, TimeZoneInfo timeZone)
  {
    ArgumentNullException.ThrowIfNull(events);
    ArgumentNullException.ThrowIfNull(timeZone);
    var days = new SortedDictionary<DateTime, List<CalendarEvent>>();
    foreach (var calendarEvent in events)
    {
      foreach (var day in DaysOf(calendarEvent, timeZone))
      {
        if (!days.TryGetValue(day, out var list))
        {
          days[day] = list = [];
        }

        list.Add(calendarEvent);
      }
    }

    return days.ToDictionary(entry => entry.Key, entry => (IReadOnlyList<CalendarEvent>)entry.Value.OrderBy(calendarEvent => calendarEvent.Start).ToArray());
  }

  // An end at local midnight belongs to the day before, so a 22:00 to 00:00 event shows on one day.
  public static IEnumerable<DateTime> DaysOf(CalendarEvent calendarEvent, TimeZoneInfo timeZone)
  {
    ArgumentNullException.ThrowIfNull(calendarEvent);
    var first = TimeZoneInfo.ConvertTime(calendarEvent.Start, timeZone).Date;
    if (calendarEvent.End is not { } end || end <= calendarEvent.Start)
    {
      yield return first;
      yield break;
    }

    var localEnd = TimeZoneInfo.ConvertTime(end, timeZone);
    var last = localEnd.TimeOfDay == TimeSpan.Zero ? localEnd.Date.AddDays(-1) : localEnd.Date;
    for (var day = first; day <= last; day = day.AddDays(1))
    {
      yield return day;
    }
  }
}
