---
status: complete
created: 2026-11-23
priority: medium
tags:
- ui
- a2ui
- extraction
depends_on:
- 001-shared-ui-extraction
- 011-a2ui-renderer-core-and-maui-host
- 014-showcase-sample
- 016-read-only-surfaces
created_at: 2026-11-23T01:53:06.262450600Z
updated_at: 2026-11-24T23:56:46.585705300Z
completed_at: 2026-11-24T23:56:46.585705300Z
transitions:
- status: planned
  at: 2026-11-24T21:05:41.889644100Z
- status: in-progress
  at: 2026-11-24T21:05:42.191820600Z
- status: complete
  at: 2026-11-24T23:56:46.585705300Z
---
# Common controls - chip, slider, stepper, progress bar, loading overlay, each with an A2UI adapter

> **Status**: in-progress · **Priority**: medium · **Created**: 2026-11-23

## Overview

The library holds only the controls that two apps shared (spec 001). The common controls below were never moved. free-friend has its own copies of them, or it uses stock MAUI with styles on each page. Chips are the worst case: each page made its own template.

This spec puts each control in the library once and gives it an A2UI adapter. free-friend spec 337 then replaces the app copies.

## Scope (fact checked 2026-11-22, free-friend `app/`)

Only common controls that free-friend uses often are in scope.

| Control | Use in free-friend today | Library source |
| --- | --- | --- |
| `ChipView` | 14 XAML files. Seven shared keys: `TodoChip`, `TodoChipLabel`, `TodoInlineChip` (`Styles.xaml`), `OptionChip`, `ChipLabel` (`LiveAvatarStylePanel`), `TimeRangeChipTemplate` (`EnergyView`), `EvalFilterChipTemplate` (`ToolPlanEvalView`). The `Pill*` color properties are on `CategoryChipItem`, `ModelTaskChipItem`, `ModelEngineChipItem`, and `AgentCardViewModel`. | New control. It is data-driven and replaces every template. |
| `SliderView` | 76 uses in 9 files. The `UnitSlider` style has 59 references. | Promote the nested `SliderAdapter.SliderView` (`Catalog/Basic/InputAdapters.cs`) to `Controls/`, with the `UnitSlider` look. Do not write a second slider. |
| `StepperView` | 12 uses in 5 files | Stock `Stepper` with the theme look |
| `ProgressBarView` | 4 files (`ChatPage`, `DownloadStatusPopup`, `ModelDetailsPage`, `ModelPickerPage`) | Stock `ProgressBar` with the theme look |
| `LoadingOverlay` | 41 `ActivityIndicator` uses in 23 files | Stock `ActivityIndicator` as an inline overlay. It reuses the content of `BusyPopup`. |

## Non-goals

- **Segmented control.** `CardToggleView` already is one. It has the `ToggleTabs` adapter, and free-friend uses it in 4 files. A second one would be a parallel code path.
- **Avatar and ring progress.** `ProfileAvatarView`, `AvatarFaceView`, and `RobotRingView` are specific to free-friend (user, 2026-11-22). They stay in the app.
- **Carousel, badge, rating, skeleton.** free-friend does not use them. Add them when an app needs them.

## Design

### Controls

- Each control is in `Controls/` and uses only theme keys from `CodeSoupCafeTheme.xaml`. It has no hard-coded colors and works in light and dark themes.
- `ChipView` is data-driven. It has text, an optional SVG icon (`SvgIcon`, spec 004), selected state, background, stroke, and text brushes, and a command. One template covers filter chips, option chips, and inline chips by its properties. It has no "Kind" enum to branch on.
- Bindable properties use the ReactiveUI rules of the library. There are no sync checks on the UI thread.
- UI text is in the library RESX. An app can override it.

### A2UI adapters

- Slider already has the basic catalog adapter. That adapter uses the promoted `SliderView`, so the slider has one copy.
- `Chip`, `Stepper`, `ProgressBar`, and `Loading` are new components in `codesoupcafe.maui/1.0`. `UseCodeSoupCafeCatalog()` registers them.
- `Chip` and `Stepper` are two-way. Each user edit raises one commit (spec 015).
- Each adapter has a read-only view (spec 016): `Chip` and `Stepper` take no input, and `ProgressBar` and `Loading` are display only.
- The catalog schema that the registry writes includes the new components, so a model can compose them.

## Plan

- [x] `ChipView` in `Controls/`, with the theme keys.
- [x] Promote `SliderView` to `Controls/` and point the basic `SliderAdapter` at it.
- [x] `StepperView`, `ProgressBarView`, and `LoadingOverlay` in `Controls/`.
- [x] `Chip`, `Stepper`, `ProgressBar`, and `Loading` adapters in `codesoupcafe.maui/1.0`.
- [x] Read-only views (spec 016) and commits (spec 015) for the two-way adapters.
- [x] Showcase pages for each control, in and outside A2UI (spec 014).
- [x] Fix the spec 011 diagram (line 62). It names a `SliderView` override that does not exist. Line 290 is already correct.
- [x] Device check of the Common controls page and the CodeSoupCafe catalog page, light and dark (user).

## Test

- [x] `CodeSoupCafeCatalogTests`: each new component is registered and in the catalog schema.
- [x] Each two-way adapter writes its value and raises one commit for each edit.
- [x] Each adapter on a read-only surface takes no input and sends no action.
- [x] The basic `SliderAdapter` and the promoted `SliderView` have the same behavior: steps snap, and the value is two-way.

## Notes

- 2026-11-22: Spec created at the user's request, after a fact check of a gap list. Corrections to that list: chips are in 14 files with 7 shared keys (not 10 files); free-friend uses `Stepper` (12 uses), so it is wrapped, not built new; the segmented control already exists as `CardToggleView`; free-friend does not use `BusyPopup`; spec 011 is wrong only in its diagram. The user confirmed that the avatar and the ring progress are specific to free-friend.
- 2026-11-24: User approved the whole library side. Built, not committed:
  - `Controls/ChipView.cs`: text, optional `IconSource` (`SvgIcon`), `IsSelected` set by the owner, `Command` and `CommandParameter`, `Tapped`, and a public `Tap()` (the gesture and tests call it). Fill, stroke, and text each have a normal and a selected value. The colors come from the style, so set `FillColor`, not `BackgroundColor`. `CscChipStyle` is the filter and option look (12,6 padding, radius 16). `CscChipCompactStyle` is the inline look (8,2, radius 10).
  - `Controls/SliderView.cs`: the promoted slider. Caption, `Minimum` (0), `Maximum` (1), `Steps`, two-way `Value`, snap, `IsDragging`, `ValueChanged`, `DragCompleted`, thumb and track colors. The default 0 to 1 range is the free-friend `UnitSlider` look, so `UnitSlider` needs no setup. The basic `SliderAdapter` draws `SliderAdapter.SliderField : SliderView`, which adds the check message and the save state.
  - `Controls/StepperView.cs`: caption, value text (`ValueFormat`, `IsValueShown`), and the stock stepper on one line. `Minimum` (0), `Maximum` (100), `Increment` (1), two-way `Value`.
  - `Controls/ProgressBarView.cs`: caption, bar, and optional percent. `Progress` is clamped to 0 to 1.
  - `Controls/LoadingOverlay.cs`: the `BusyPopup` spinner and message. With no `Body` it is an inline row that takes no touch. With a `Body` it covers the body with a centered card while `IsLoading`. The spinner runs only while shown.
  - A value set out of range comes back clamped (and snapped on the slider), so `Value` always equals the shown value.
  - Theme keys at the end of `CodeSoupCafeTheme.xaml`: `CscChip*` colors and brushes (the free-friend `TodoChip` and filter chip colors), `CscSliderStyle`, `CscStepperStyle`, `CscProgressBarStyle`, `CscLoadingCover*`, and `CscLoadingStyle`.
  - `Catalog/Library/CommonControlAdapters.cs`: `Chip` (`text`, `icon`, two-way boolean `value`, `action`), `Stepper` (`label`, two-way `value`, `min`, `max`, `step`), `ProgressBar` (`label`, `value` 0 to 1), and `Loading` (`text`, `active`, default true). `UseCodeSoupCafeCatalog()` registers them. A Chip or Stepper edit writes and commits once. On a read-only surface the two-way views take no input.
  - Showcase: `Library/CommonControlsPage.cs` (route `CommonControls`) shows each control outside A2UI: filter chips (one on), option chips (many on), a compact chip, an icon chip, a unit slider and a stepped slider, two steppers, two progress bars, and the inline and covering loading forms. `library_catalog.jsonl` adds a Common controls section with the four components, and the CodeSoupCafe catalog page has "Agent: advance progress" and "Agent: toggle loading". 29 new sample strings (`ResetButton` already existed).
  - Tests: new `CommonControlAdapterTests` (14). `CodeSoupCafeCatalogTests` lists the 7 library components. `SurfaceRendererTests` uses `SliderAdapter.SliderField`. Filtered run of `CommonControlAdapterTests`, `CodeSoupCafeCatalogTests`, `SurfaceRendererTests`, and `SampleStreamTests`: 88 passed.
  - Spec 011 diagram fixed.
  - Next: the user checks both pages on a device, then free-friend spec 337 slice 2b (a behavior list per chip template, then each use to the library control).
- 2026-11-24: free-friend spec 337 slice 2b (chips) needed more from `ChipView`, so no app look or behavior is lost (user: keep each look). Built, not committed:
  - `SelectedStrokeThickness` (NaN keeps `StrokeThickness`), `IconColor`, `IconSpacing`, and `IsIconAfterText`.
  - An icon tap target: `IconCommand`, `IconCommandParameter`, and `IconDescription`. The icon host gets a 6,4 hit area, and a tap on it does not tap the chip. The free-friend task filter uses it for the remove mark.
  - A description that the owner sets is kept. Otherwise the text is the description.
  - The chip takes a tap only while it has a `Command` or a `Tapped` handler, so a display badge inside a tappable card passes the tap on. `IsTapTarget` shows it.
  - Two looks: `CscChipOutlineStyle` (selected keeps the fill and gets the accent outline, thickness 2) and `CscChipClearStyle` (no fill until selected, then a #42A5F5 fill with white text).
  - 8 new `CommonControlAdapterTests`; 22 of 22 pass.
- 2026-11-24: Review fixes in `ChipView`: the constructor reads the normal stroke width first and sets the default style last; the row is a `Grid`, so the text wraps in a narrow parent, with no gap while no icon shows; the stroke brush can be null; an owner description is kept by a flag; the icon takes no input. With `SelectedStrokeThickness` set, `StrokeThickness` is the chip's own value and cannot be bound. 25 of 25 `CommonControlAdapterTests` pass, and 67 of 67 catalog and renderer tests.
- 2026-11-24: Device checks done (user). All checks of this spec pass.
- 2026-11-24: free-friend spec 337 slice 2b (sliders). The user: "take all from free friend as to model from and augment". `SliderView` takes the free-friend slider. Built, not committed:
  - `MaximumTrackColor` and `DisabledColor`. While the slider or any parent is disabled, the thumb and both tracks use `DisabledColor`. An unset color clears the inner value, so an app's implicit `Slider` style still applies.
  - `CscSliderStyle` is the free-friend look: thumb and track #007AFF light and white dark, the rest of the track #C8C8C8 / #404040, disabled #ACACAC / #404040 (keys `CscSlider*`).
  - `Description` sets the screen reader description on the inner `Slider` only. `SemanticProperties.Description` would land on the layout.
  - `Value` is coerced, as on the stock slider. A bound value out of range is not written back to the source. A range change refits the value and writes it back, as the stock slider does. Review finding: the old clamp in `propertyChanged` wrote a playback position of 1 back before the duration arrived.
  - 8 new `CommonControlAdapterTests`, two of them side by side with the stock `Slider`; 32 of 32 pass, and 67 of 67 catalog and renderer tests.
- 2026-11-24: free-friend spec 337 slice 2b (stepper, progress bar, spinner). The same rule: the free-friend look is the model. Built, not committed:
  - `StepperView`: `Value` is coerced, as on the stock stepper. A bound value out of range is not written back. A range change refits the value and writes it back, as the stock stepper does. With no `Label`, the value text takes the caption place, so `ValueFormat` can hold the words ("Iterations: {0}"). This is the free-friend row: one label and the stepper. New `FontSize`, `FontAttributes`, and `TextColor` reach the caption and the value text only when set. The screen reader description is the `Label`, or the value text when there is no `Label`.
  - `ProgressBarView`: `BarHeight` (-1 keeps the platform height). A null `ProgressColor` clears the inner value, so an app's implicit `ProgressBar` style applies.
  - `LoadingOverlay`: `SpinnerSize` (unset: 24 inline, 32 over a body; -1 is the platform size). The inline form shows only while `IsLoading`, so a stopped row leaves no margin or stack spacing. A null `SpinnerColor` or `MessageColor` clears the inner value.
  - An app can replace `CscLoadingStyle` with its own spinner look. free-friend does this (its color, the platform size).
  - 7 new `CommonControlAdapterTests`, two of them side by side with the stock `Stepper`. Filtered run of `CommonControlAdapterTests`, `CodeSoupCafeCatalogTests`, and `SurfaceRendererTests`: 106 of 106 pass.
  - Review fixes: a disabled `StepperView` disables only the stepper; the caption and value text keep their look, as a label beside a stock stepper does. `ProgressBarView` has column spacing only while the percent shows, so a set width all goes to the bar. 3 more tests, one for an agent data update on a `Stepper` with no commit. 109 of 109 pass.
