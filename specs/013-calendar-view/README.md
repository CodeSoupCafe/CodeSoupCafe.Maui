---
status: in-progress
created: 2026-11-22
priority: high
tags:
- calendar
- a2ui
- controls
depends_on:
- 002-library-baseline
- 011-a2ui-renderer-core-and-maui-host
created_at: 2026-11-22T23:21:29.266795400Z
updated_at: 2026-11-22T23:39:17.388601500Z
transitions:
- status: planned
  at: 2026-11-22T23:39:17.299741Z
- status: in-progress
  at: 2026-11-22T23:39:17.388601500Z
---
# Calendar view - month, week, and a day's event list, in and outside A2UI

## Problem

The library has no calendar. Apps need to show events in a full month, in a week, and as the event list of one day. An agent also needs to show a calendar on an A2UI surface.

## Goal

`CalendarView` in `CodeSoupCafe.Maui`, on the maintained `Plugin.Maui.Calendar` package (MIT, 3.3.0, net10 on every platform). It shows a month, a week, or one day's events, with the library theme. A `Calendar` component in the `codesoupcafe.maui/1.0` A2UI catalog wraps it.

## Non-goals

- No device calendar access (no read or write of the user's calendar). An app loads its own events.
- No event editing (no drag, no resize, no create on tap). A tap raises an event or an A2UI action.
- No hand-written month grid. The package draws the days.

## Design

```mermaid
flowchart LR
  E[CalendarEvent list<br/>id, title, start, end, color] --> V[CalendarView]
  V --> P[Plugin.Maui.Calendar<br/>Calendar control]
  M[CalendarViewMode<br/>Month, Week, Day] --> V
  V --> T[EventTapped, DayTapped<br/>SelectedDate two-way]
  A[A2UI Calendar component] --> V
```

### Library control

- `CalendarEvent`: `Id`, `Title`, `Start`, `End` (`DateTimeOffset`), optional `Color`, optional `Description`. All day when `End` is null.
- `CalendarView : ContentView` hosts one package `Calendar`. Bindable properties: `Events` (`IReadOnlyList<CalendarEvent>`), `Mode` (`CalendarViewMode`: `Month = 0`, `Week = 1`, `Day = 2`), `SelectedDate` (`DateTime?`, two-way), `ShownDate`, `FirstDayOfWeek`, `Culture` (default the current culture).
- The view groups the events by local day into the package `EventCollection`. An event that spans days shows on each day.
- Month: `CalendarLayout = Month`, event dots, the selected day's events listed under it. Week: `CalendarLayout = Week`, the same list. Day: the week strip stays for moving between days, and the selected day's event list fills the view.
- Events: `EventTapped(CalendarEvent)`, `DayTapped(DateTime)`. `ShownRangeChanged(start, end)` tells the app when to load events for the visible range.
- Theme: new keys in `CodeSoupCafeTheme.xaml` (`CscCalendarStyle`, colors for selected day, today, event dot, other month days) with light and dark values. An app overrides a key to restyle it.
- Rules: no "Kind" switch on the mode (a mode-to-settings table), ILogger only, explicit enum values, no abbreviations, UTC round-trip strings where a time is stored or sent.

### A2UI component

`Calendar` in `codesoupcafe.maui/1.0`:

| Property | A2UI type | Maps to |
| --- | --- | --- |
| `events` | `DynamicValue` (array of `{id, title, start, end, color}`) | `Events` |
| `view` | `DynamicString` (`month`, `week`, `day`) | `Mode` |
| `selectedDate` | two-way `DynamicString` (ISO 8601 date `yyyy-MM-dd`) | `SelectedDate` |
| `shownDate` | `DynamicString` | `ShownDate` |
| `action` | action | sent on an event tap (`eventId`, `date`) and on a day tap (`date`) |

Times in `events` are ISO 8601 with an offset. A bad event is skipped and reported once as `VALIDATION_FAILED`.

## Slices

1. **Library control.** Package reference, `CalendarEvent`, `CalendarView`, the three modes, events by day, taps, theme keys. Tests: grouping by local day, a multi-day event, mode settings, selection.
2. **A2UI component.** `CalendarAdapter` and its schema in `UseCodeSoupCafeCatalog`. Tests: events parse from the data model, a bad event is skipped with one error, selected date is two-way, the action context gets `eventId` and `date`.
3. **Sample pages.** In spec 014: a library page and an A2UI page.

## Test plan

- xUnit in `CodeSoupCafe.Maui.Tests` (grouping and modes) and `CodeSoupCafe.Maui.AgentUI.Tests` (component).
- Device checks (swipe between months, tap feel, dark mode) are the user's.

## Open questions

None.

## Progress

- 2026-11-22: Spec created at the user's request for the showcase sample. Board and search: no calendar spec. User decisions: base it on `Plugin.Maui.Calendar`; also an A2UI `Calendar` component in `codesoupcafe.maui/1.0`.
- 2026-11-22: Slice 1 done (`CalendarViewTests`, 9 pass). `Controls/Calendar/CalendarEvent.cs` and `CalendarView.cs`, namespace `CodeSoupCafe.Maui.Controls` like the other controls (a `Calendar` namespace segment would clash with the package type). `Plugin.Maui.Calendar` 3.3.0 needs no registration in `MauiProgram`. Decisions:
  - `CalendarEvent` is a record: `Id`, `Title`, `Start`, optional `End` (none means all day), `Color`, `Description`. `TimeRangeText` is the local start and end, empty when all day.
  - `CalendarEventDays.Group(events, timeZone)` groups by local day and sorts by start. A multi-day event shows on each day; an end at local midnight belongs to the day before. The time zone is a parameter, so the tests pin it.
  - Modes are a table (`CalendarModeSettings.For`): Month and Week use the package grid with its `WeekLayout` and the selected day's event list under it. Day hides the grid and shows the library's own day header (back and forward `SvgButton`s, the long date) over a list of that day's events. The package arrows move by a week, not a day, so the day view needs its own header.
  - Each day's events go into the package `EventCollection` as a list that implements `IMultiEventDay`: one dot color per event, at most five, and an event with no color uses the themed dot color.
  - `SelectedDate` and `ShownDate` bind two-way to the package; `Culture` and `FirstDayOfWeek` one-way. Events: `EventTapped`, `DayTapped` (from `DayTappedCommand`), `ShownRangeChanged` (from `ShownDatesChanged`).
  - Theme: `CscCalendarStyle` in `CodeSoupCafeTheme.xaml` sets every package color with light and dark values. (Superseded by the theme redesign below.)
  - `GlobalStrings.CalendarNoEvents` ("No events") is the empty list text.
  - The package calendar needs a dispatcher when it is created. The tests use `tests/CodeSoupCafe.Maui.Tests/InlineDispatcher.cs` (work runs at once; timers never fire), linked into the AgentUI tests too.
- 2026-11-22: Slice 2 done (`CalendarAdapterTests`, 4 pass; the catalog schema test now lists Calendar). `Catalog/Library/CalendarAdapter.cs`, registered by `UseCodeSoupCafeCatalog`. Decisions:
  - `events` is resolved, then each item parses: `id` and `title` are required, `start` and `end` are ISO 8601 with an offset, `color` is any MAUI color string. A bad item is skipped and reported as `VALIDATION_FAILED` (once per distinct message). The events regroup only when their JSON changes.
  - `view` maps `month`, `week`, `day` by a table; another value is reported. `selectedDate` is two-way as `yyyy-MM-dd`; `shownDate` is one-way.
  - An event tap runs `action` with `eventId` and `date`; a day tap with `date`. Keys the agent set keep the agent's value.
  - `ComponentContext.ReportError(code, message)` is new, so an adapter can report a bad item through the renderer's de-duplicated error path.
  - The calendar is 480 units high on a surface, because the grid and its list need room.
- 2026-11-22: Open: the device checks (swipe between months, taps, dark mode, the day view header).
- 2026-11-22: Theme redesign at the user's request (the first look was poor). Tests: `CalendarViewTests` 9 pass, `CalendarAdapterTests` 4 pass. Decisions:
  - A pastel palette with light and dark values: `CscCalendarSurface*`, `CscCalendarDayFill*`, `CscCalendarDayText*`, `CscCalendarOtherDay*`, `CscCalendarAccent*`, `CscCalendarOnAccent*`. An app restyles the calendar by defining these keys.
  - The whole view sits on a rounded surface Border (`CscCalendarSurfaceStyle`), in every mode.
  - One header row (`HeaderSectionTemplate`): back arrow, a month picker chip, a year picker chip, forward arrow. The pickers set the package `Month` and `Year`, which move `ShownDate`. The arrows bind to the package `PrevLayoutUnitCommand` and `NextLayoutUnitCommand`, so a week moves by a week. The year list is the shown year plus or minus 100 and moves only when an arrow leaves it.
  - `CalendarHeaderPicker` is a `Picker` type for the header. `UseCodeSoupCafeMaui` maps it to draw no native underline (Android) or border (iOS, Mac Catalyst). Other pickers keep their look.
  - Day cells come from `CscCalendarDayTemplate` (`DayViewTemplate`): a rounded cell filled for this month's days, clear with faded text for other months' days, an accent ring for today, an accent fill for the selected day, lower opacity when disabled, and the event dots under the number. The package keeps the tap and swipe on the cell.
  - The cell is layers (`CscCalendarDayFillStyle`, `CscCalendarDaySelectedFillStyle`, `CscCalendarDayTodayRingStyle`, `CscCalendarDayLabelStyle`, `CscCalendarDaySelectedLabelStyle`). Theme colors sit only in base setters; triggers set plain values (visibility, opacity, bold). The package warns that theme-bound trigger values may not revert on reused cells after a theme change.
  - The footer (selected date text and collapse arrow) is hidden (`FooterSectionVisible` false) for a simpler look. Swipe up to hide is off (`SwipeUpToHideEnabled` false), because without the footer nothing brings the grid back.
  - The year list stays inside `MinimumDate` and `MaximumDate`, and rebuilds when they or the culture change.
  - The day view header uses the same arrow style, and its title uses `CscCalendarTitleStyle`. Other new keys: `CscCalendarSurfaceStyle`, `CscCalendarArrowStyle`, `CscCalendarPickerChipStyle`, `CscCalendarPickerStyle`.
  - Not covered: Windows keeps the native `ComboBox` border in the chips. The arrows and pickers have no screen reader descriptions yet.
  - Open device checks: dark mode toggle with a selected day and today on screen, Month to Week to Month keeps the header, the picker underline on Android.
