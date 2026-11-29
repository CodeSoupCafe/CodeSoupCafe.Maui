namespace CodeSoupCafe.Maui.AgentUI.Catalog.Library;

using System.Globalization;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.Controls;
using Microsoft.Extensions.Logging;

/// <summary>Calendar on CalendarView: events from data, a view of month, week, or day, a two-way selected date, and an action on an event or day tap.</summary>
public sealed class CalendarAdapter : ComponentAdapter<CalendarAdapter.CalendarComponentView>
{
  public const string DateFormat = "yyyy-MM-dd";

  private static readonly IReadOnlyDictionary<string, CalendarViewMode> Modes = new Dictionary<string, CalendarViewMode>(StringComparer.Ordinal)
  {
    ["month"] = CalendarViewMode.Month,
    ["week"] = CalendarViewMode.Week,
    ["day"] = CalendarViewMode.Day,
  };

  private static readonly Lazy<JsonObject> CalendarSchema = new(BuildSchema);

  public override string ComponentName => LibraryComponent.Calendar;

  public override JsonObject Schema => (JsonObject)CalendarSchema.Value.DeepClone();

  protected override CalendarComponentView CreateView(ComponentContext context)
  {
    var view = new CalendarComponentView { HeightRequest = LibraryTheme.CalendarHeight };

    // On a read-only surface a tap runs no action; the selection goes back to the model value in Write.
    view.EventTapped += (_, calendarEvent) =>
    {
      if (!context.Surface.IsReadOnly)
      {
        context.RunAction(BasicProperty.Action, new Dictionary<string, JsonNode?>(StringComparer.Ordinal)
        {
          [LibraryProperty.EventId] = JsonValue.Create(calendarEvent.Id),
          [LibraryProperty.Date] = JsonValue.Create(calendarEvent.Start.ToLocalTime().ToString(DateFormat, CultureInfo.InvariantCulture)),
        });
      }
    };
    view.DayTapped += (_, e) =>
    {
      if (!context.Surface.IsReadOnly)
      {
        context.RunAction(BasicProperty.Action, new Dictionary<string, JsonNode?>(StringComparer.Ordinal)
        {
          [LibraryProperty.Date] = JsonValue.Create(e.Start.ToString(DateFormat, CultureInfo.InvariantCulture)),
        });
      }
    };
    view.PropertyChanged += (_, e) =>
    {
      if (e.PropertyName == nameof(CalendarView.SelectedDate) && context.Node[LibraryProperty.SelectedDate] is not null)
      {
        context.Write(LibraryProperty.SelectedDate, view.SelectedDate is { } date ? JsonValue.Create(date.ToString(DateFormat, CultureInfo.InvariantCulture)) : null);
        context.Commit(LibraryProperty.SelectedDate);
      }
    };
    return view;
  }

  protected override void UpdateView(CalendarComponentView view, ComponentContext context)
  {
    ApplyEvents(view, context);
    if (context.String(LibraryProperty.View) is { } mode)
    {
      if (Modes.TryGetValue(mode, out var parsed))
      {
        view.Mode = parsed;
      }
      else
      {
        context.ReportError(A2UIErrorCodes.ValidationFailed, $"The view '{mode}' is not month, week, or day.");
      }
    }

    if (context.Node[LibraryProperty.SelectedDate] is not null)
    {
      var selected = ParseDate(context.String(LibraryProperty.SelectedDate));
      if (view.SelectedDate != selected)
      {
        view.SelectedDate = selected;
      }
    }

    if (ParseDate(context.String(LibraryProperty.ShownDate)) is { } shown && view.ShownDate != shown)
    {
      view.ShownDate = shown;
    }
  }

  // The events regroup only when their JSON changed, so a selection change does not rebuild the month.
  private static void ApplyEvents(CalendarComponentView view, ComponentContext context)
  {
    var resolved = context.Resolve(context.Node[LibraryProperty.Events]);
    var json = resolved?.ToJsonString() ?? string.Empty;
    if (json == view.LastEventsJson)
    {
      return;
    }

    view.LastEventsJson = json;
    var events = new List<CalendarEvent>();
    if (resolved is JsonArray array)
    {
      foreach (var item in array)
      {
        if (TryParseEvent(item, out var calendarEvent, out var problem))
        {
          events.Add(calendarEvent);
        }
        else
        {
          context.ReportError(A2UIErrorCodes.ValidationFailed, problem);
        }
      }
    }
    else if (resolved is not null)
    {
      context.ReportError(A2UIErrorCodes.ValidationFailed, "The events must be an array.");
    }

    context.Logger.LogDebug("[A2UI] Calendar {ComponentId} shows {Count} events", context.Node.Id, events.Count);
    view.Events = events;
  }

  private static bool TryParseEvent(JsonNode? item, out CalendarEvent calendarEvent, out string problem)
  {
    calendarEvent = null!;
    if (item is not JsonObject value || Text(value, LibraryProperty.Id) is not { } id || Text(value, LibraryProperty.Title) is not { } title)
    {
      problem = "An event needs an id and a title.";
      return false;
    }

    if (!TryParseTime(Text(value, LibraryProperty.Start), out var start))
    {
      problem = $"The event '{id}' needs a start in ISO 8601 with an offset.";
      return false;
    }

    DateTimeOffset? end = null;
    if (Text(value, LibraryProperty.End) is { } endText)
    {
      if (!TryParseTime(endText, out var parsedEnd))
      {
        problem = $"The end of event '{id}' is not ISO 8601 with an offset.";
        return false;
      }

      end = parsedEnd;
    }

    Color? color = null;
    if (Text(value, LibraryProperty.Color) is { } colorText && !Color.TryParse(colorText, out color))
    {
      problem = $"The color of event '{id}' is not a color.";
      return false;
    }

    calendarEvent = new CalendarEvent(id, title, start, end, color, Text(value, LibraryProperty.Description));
    problem = string.Empty;
    return true;
  }

  private static bool TryParseTime(string? text, out DateTimeOffset time) =>
    DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out time);

  private static DateTime? ParseDate(string? text) =>
    DateTime.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

  private static string? Text(JsonObject value, string name) => value[name] is JsonValue node && node.TryGetValue<string>(out var text) && !string.IsNullOrEmpty(text) ? text : null;

  private static JsonObject BuildSchema()
  {
    static JsonObject Reference(string commonType, string description) => new() { ["$ref"] = $"common_types.json#/$defs/{commonType}", ["description"] = description };
    return new JsonObject
    {
      ["type"] = "object",
      ["description"] = "A calendar: a month, a week, or one day's event list. Tap an event or a day to run the action.",
      ["properties"] = new JsonObject
      {
        ["component"] = new JsonObject { ["const"] = LibraryComponent.Calendar },
        [LibraryProperty.Events] = Reference("DynamicValue", "An array of events {id, title, start, end, color, description}. start and end are ISO 8601 with an offset; an event with no end is all day; color is a hex color."),
        [LibraryProperty.View] = Reference("DynamicString", "month, week, or day. Default month."),
        [LibraryProperty.SelectedDate] = Reference("DynamicString", "Two-way. The selected day, yyyy-MM-dd."),
        [LibraryProperty.ShownDate] = Reference("DynamicString", "The month or week to show, yyyy-MM-dd."),
        [BasicProperty.Action] = Reference("Action", "Runs on an event tap (the event context gets eventId and date) and on a day tap (date)."),
        ["weight"] = new JsonObject { ["$ref"] = "#/$defs/Weight" },
      },
      ["required"] = new JsonArray("component", LibraryProperty.Events),
    };
  }

  /// <summary>The calendar of one Calendar component. It keeps the events JSON it last grouped.</summary>
  public sealed class CalendarComponentView : CalendarView
  {
    internal string? LastEventsJson { get; set; }
  }
}
