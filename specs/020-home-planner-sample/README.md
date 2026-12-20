---
status: in-progress
created: 2026-12-20
priority: high
tags:
- sample
- showcase
- readme
- theme
depends_on:
- 014-showcase-sample
created_at: 2026-12-20T02:45:27.385841900Z
updated_at: 2026-12-20T02:46:01.876004900Z
transitions:
- status: planned
  at: 2026-12-20T02:46:01.462110100Z
- status: in-progress
  at: 2026-12-20T02:46:01.876004900Z
---
# Home planner sample and light and dark README

## Problem

The README shows every control in dark mode only. The showcase pages look like test pages: buttons, status lines and made-up people. A reader cannot see what the controls do in a real app. Two dark mode defects also show in the screenshots.

## Goal

1. The sample opens on a small home planner that a person can use. What the user enters is saved.
2. The README shows each control in light and in dark, side by side.

## User decisions (2026-12-19)

- Add the planner as the first screen. Keep the 9 control pages as reference.
- README: light and dark side by side in the controls table. The 3 clips at the top follow the reader's GitHub theme.
- Fix both dark defects: calendar weekday names (library theme) and the icon gallery (sample).

## Design

```mermaid
flowchart LR
  M["PlannerPage<br/>NavigationMenu"] --> R["Rooms<br/>VectorCanvasView"]
  M --> T["Tasks<br/>CollectionView, FastScrollBar"]
  M --> C["Dates<br/>CalendarView"]
  R --> V[PlannerViewModel]
  T --> V
  C --> V
  V --> S["SqlitePlannerRepository<br/>planner.db"]
```

| Part | Control it shows |
| --- | --- |
| Home screen, folds into a strip | `NavigationMenu`, `NavigationMenuStrip`, `ReflectionTextView` |
| Rooms: tap a room to see its tasks | `VectorCanvasView`, minimap |
| Tasks, sorted A to Z | `FastScrollBar`, `SvgButton`, `ObservableRangeCollection` |
| Task menu: done, share, archive | `ActionMenuOverlay`, `ShareQrPopup` |
| Dates | `CalendarView`, `CardToggleView` |
| Scan a shared task | `QrScannerPage` |
| System, light or dark | `CardToggleView`, `ToggleIconButton` |

- **Only seeded data:** a starter home (6 rooms and a home care checklist), written one time when the database has no rooms. Everything else is the user's.
- **Storage:** tables `planner_rooms` and `planner_tasks`. Times are UTC "O" text. A filtered fact has its own column.
- **No delete.** Archive sets a time and a typed reason.
- **One floor plan builder.** The planner, the vector canvas page and the A2UI catalog page use the same one. It has a light and a dark palette.
- **Theme choice** is saved in `Preferences` and set through `UserAppTheme`, so a capture never changes the phone's own setting.

## Slices

1. Dark fixes: weekday style in `CscCalendarStyle`; `CscIconStyle` and `CscIconButtonStyle` in the sample.
2. Planner data: repository, starter home, view model, tests.
3. Planner pages, theme toggle, shell entry.
4. Capture flows for light and dark. The user deploys, then approves each picture.
5. README and `docs/nuget-readme.md` with the new pictures.

## Test plan

- Filtered unit tests for the repository, the view model and the floor plan.
- A scratch compile of the page sources.
- Device checks of the pages are the user's.

## Progress

- 2026-12-19: Spec created. Board and search: 014 owns the showcase; no spec covers light mode pictures.
- 2026-12-19: Slices 1 to 3 are in code. 14 new tests pass (`SamplePlannerTests`), and the related sample and calendar tests pass. A scratch compile of the sample sources has 0 errors; it does not compile XAML. Nothing is checked on a device yet. Decisions:
  - The starter home has 6 rooms and 36 home care tasks, so the list is long enough for the fast scroll bar.
  - A due day is stored as midnight UTC, so it stays the same day in every time zone.
  - `FloorPlanSvg` replaces the private builder of `VectorCanvasPage`. The room ids are the same, so the A2UI and AG-UI pages still find them.
  - The plugin's weekday names had no style, so they were black in both themes. `CscCalendarStyle` now sets `DaysTitleLabelStyle` and `WeekendTitleStyle` to the new `CscCalendarWeekdayStyle`.
  - Scan adds a task only for a room in this home, and asks first. A payload with a bad signature is refused.
- 2026-12-19: Slice 4 started. Flows `readme-light` and `readme-dark` take every shot in one theme, and set it inside the app. The four older flows reach the canvas page through the new `open-library` flow, because the app now starts on the planner. Open: the user's deploy, then the shots and clips.
- 2026-12-19: Code review done and its findings fixed; 15 planner tests pass and the scratch compile has 0 errors. Fixed: banner text was near-white in light mode and the mascot black in dark mode (`ShowcasePage.Banner` now gives both a color, also on the Popups page); a change rebuilt every row and now updates one; the first room is now outlined at start; the floor plan on the A2UI and AG-UI pages uses the theme on screen when the page opens; "System" now resolves to light or dark.
- Check first on the device: the planner opens (first sample page with constructor injection), and the calendar weekday names are readable in dark mode.
- 2026-12-19: First device run. The planner opens and the weekday names are readable in dark. Every shot and the 3 clips exist in both themes, outside the repo. Findings:
  - Android's expanded dark theme (`accessibility_force_invert_color_enabled`) inverts a light app while the phone is in dark mode. Take light shots with the phone in light mode.
  - A flow's `stop` shows the app underneath for a moment. Go to the home screen before a run, so it is the launcher.
  - Fixed: the System button showed a telephone; the task count covered the name "Bedroom"; the Lists shot was taken while the list moved.
  - Fixed in the library with the user's approval: Android drew the shadow of the closed `ActionMenuOverlay` card, a grey smudge at the top left of each page in light mode. The hidden card now has a shadow with opacity 0; showing it clears that value, so the style's shadow returns. Tests: `ActionMenuOverlayTests`. Checked on the device: the closed card leaves nothing on the page, and the open menu keeps its shadow.
- 2026-12-19: Second device run, with all fixes deployed. All 15 shots and the 3 clips are taken again in both themes and looked at; the user approved them.
- 2026-12-19: Slice 5 is done in the working tree, not committed. Decisions:
  - Every screenshot loses the status bar (the top 120 of 1600 px) and is 900 px wide.
  - The dark file keeps the old name and the light file ends in `-light`. The published NuGet page links to `sample-navigation-menu.webp`, so that name must stay. `docs/nuget-readme.md` needs no edit.
  - Controls: text on one row, then light and dark at half width each. With the text beside them, the pictures were too small to read.
  - The clips and the six planner pictures use `<picture>`, so they follow the reader's GitHub theme.
- The starter task titles stay in `StarterHome.cs`, as sample data, like the calendar events of spec 014.
