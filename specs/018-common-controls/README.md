---
status: draft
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
updated_at: 2026-11-23T01:53:06.262450600Z
---

# Common controls - chip, slider, stepper, progress bar, loading overlay, each with an A2UI adapter

> **Status**: draft · **Priority**: medium · **Created**: 2026-11-23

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

- [ ] `ChipView` in `Controls/`, with the theme keys.
- [ ] Promote `SliderView` to `Controls/` and point the basic `SliderAdapter` at it.
- [ ] `StepperView`, `ProgressBarView`, and `LoadingOverlay` in `Controls/`.
- [ ] `Chip`, `Stepper`, `ProgressBar`, and `Loading` adapters in `codesoupcafe.maui/1.0`.
- [ ] Read-only views (spec 016) and commits (spec 015) for the two-way adapters.
- [ ] Showcase pages for each control, in and outside A2UI (spec 014).
- [ ] Fix the spec 011 diagram (line 62). It names a `SliderView` override that does not exist. Line 290 is already correct.

## Test

- [ ] `CodeSoupCafeCatalogTests`: each new component is registered and in the catalog schema.
- [ ] Each two-way adapter writes its value and raises one commit for each edit.
- [ ] Each adapter on a read-only surface takes no input and sends no action.
- [ ] The basic `SliderAdapter` and the promoted `SliderView` have the same behavior: steps snap, and the value is two-way.

## Notes

- 2026-11-22: Spec created at the user's request, after a fact check of a gap list. Corrections to that list: chips are in 14 files with 7 shared keys (not 10 files); free-friend uses `Stepper` (12 uses), so it is wrapped, not built new; the segmented control already exists as `CardToggleView`; free-friend does not use `BusyPopup`; spec 011 is wrong only in its diagram. The user confirmed that the avatar and the ring progress are specific to free-friend.
