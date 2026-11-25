---
status: in-progress
created: 2026-11-22
priority: high
tags:
- sample
- showcase
- a2ui
- ag-ui
depends_on:
- 011-a2ui-renderer-core-and-maui-host
- 012-vector-canvas-view
- 013-calendar-view
created_at: 2026-11-22T23:21:29.362860600Z
updated_at: 2026-11-22T23:39:17.573724400Z
transitions:
- status: planned
  at: 2026-11-22T23:39:17.478353300Z
- status: in-progress
  at: 2026-11-22T23:39:17.573724400Z
---
# Showcase sample app - every library control and every A2UI and AG-UI behavior

## Problem

`samples/AgentUI.Sample` has two pages: the contact form replay and the vector canvas. Most library controls and most A2UI and AG-UI behavior cannot be seen or checked on a device. The sample also does not merge the library theme, so the library controls show without their styles.

## Goal

One sample app that shows every library control and every A2UI and AG-UI behavior, each on its own page, so the user can check them on a device. It needs no server, no keys, and no network.

## Non-goals

- No AdMob page and no in-app billing page (user choice).
- No live AG-UI endpoint. A scripted agent in the app plays the agent side.
- No new library behavior only for the sample. A gap the sample finds goes to the spec of that control.

## Design

### Structure

A Shell with a flyout. Three groups, one page per item:

```mermaid
flowchart LR
  S[Shell flyout] --> L[Library controls]
  S --> A[A2UI]
  S --> G[AG-UI]
  L --> L1[Vector canvas, minimap, overlays, gestures]
  L --> L2[Icons and buttons: SvgIcon, SvgButton, ToggleIconButton, CardToggleView, InfoButton, InfoNotch]
  L --> L3[Navigation menu: item, list, strip, pins]
  L --> L4[Popover menu: ActionMenuOverlay]
  L --> L5[Lists: FastScrollBar, ScrollSettleBehavior, SnapshotCanvasView tiles, ItemGalleryView]
  L --> L6[Popups and hosts: BusyPopup, TabSwipeHost, ReflectionTextView]
  L --> L7[QR share: QR image, share popup, scanner page]
  L --> L8[Calendar: month, week, day]
  A --> A1[Basic catalog: all 18 components]
  A --> A2[Functions and checks]
  A --> A3[Data binding and templates, with a live data model view]
  A --> A4[Actions, action gate, sent messages]
  A --> A5[Accessibility]
  A --> A6[CodeSoupCafe catalog: Icon, Tabs, ToggleTabs, VectorCanvas, Calendar]
  A --> A7[Contact form replay]
  G --> G1[Scripted AG-UI agent: building then paint, user action round trip, renderer function call, catalog context]
```

### Shared parts

- `App.xaml` merges `CodeSoupCafeTheme`, so every control has its styles and dark mode.
- An A2UI page is one `A2UISurfaceView` over an `InProcessA2UITransport`, fed from a recorded JSONL stream in `Resources/Raw` (one file per page). The page shows the messages the renderer sends, and for the binding page the live data model.
- All text is in `SampleStrings.resx`. No magic strings in code.
- The action gate page uses an `IActionGate` that asks the user in a dialog on the main thread.

### Scripted AG-UI agent

- `ScriptedAGUIAgent` emits real `AGUI.Abstractions` events into an `AGUIA2UITransport`: an `a2ui-surface` snapshot with `status: building`, then the painted snapshot, then a longer snapshot (only new operations apply).
- A user action arrives as `forwardedProps.a2uiAction`. The agent answers with a new snapshot that changes the data model.
- A button makes the agent send a `CUSTOM` `a2ui` event with `callRendererFunction` `zoomToFit` to a VectorCanvas, and the page shows the `forwardedProps.a2ui` answer.
- The page shows the catalog context entry the app would send with each run.
- The agent is event-driven: it acts only when a run starts or a button is tapped. No timers.

## Slices

1. **Shell and theme.** Flyout with the three groups, theme merge, the two existing pages moved in.
2. **Library pages.** One page per control group (L1 to L7).
3. **A2UI pages.** A1 to A7, with JSONL streams and the message and data model views.
4. **AG-UI page.** The scripted agent (G1).
5. **Calendar pages.** L8 and the Calendar on A6, after spec 013.

## Test plan

- The sample compiles in the user's build. Each recorded JSONL stream is also loaded by a filtered test in `CodeSoupCafe.Maui.AgentUI.Tests`, so a bad stream fails a test, not the device run.
- The scripted agent's event sequence is tested against the transport.
- Device checks of every page are the user's.

## Open questions

None.

## Progress

- 2026-11-22: Spec created at the user's request ("the sample should showcase all components and behavior in and outside of A2UI and AG-UI"). Board and search: no showcase spec. User decisions: a scripted local AG-UI agent; include the QR scanner page; add a calendar (spec 013); no AdMob and no billing pages.
- 2026-11-22: Slices 1 to 4 done. Tests: `SampleStreamTests` (7) and `ScriptedAGUIAgentTests` (3) pass. A scratch compile of every page source (no app, shell, or platform code) has 0 errors. The user builds and runs the app. Decisions:
  - Shell flyout with three groups: Library controls (8 pages), A2UI (7 pages), AG-UI (1 page). `App.xaml` merges `CodeSoupCafeTheme` first. `MauiProgram` adds `UseBarcodeScanning()`; the camera permission is in the Android manifest and the iOS and Mac Catalyst `Info.plist`.
  - Folders: `Showcase/` (the page base `ShowcasePage`, `A2UIDemo`, `A2UIStreamPage`), `Library/`, `A2UIPages/`, `AGUI/` (namespace `AGUIPages`, because a namespace segment named `AGUI` hides `AGUI.Abstractions`).
  - `ShowcasePage` puts the one `ActionMenuOverlay` last in the root grid, so `InfoButton`, `InfoNotch`, and menus find it. A page with a canvas or a list uses a body that does not scroll.
  - Library pages: vector canvas (all gestures, rotation opt-in, grid, selection, and crosshair overlays, corner minimap and its corner, a standalone `VectorMinimapView`, zoom commands, an `IDrawable` chart through `DrawableVectorSource`); icons and buttons (`SvgIcon` with the library icons and inline Material SVG, `SvgButton`, `ToggleIconButton`, `CardToggleView` shrink and scroll, `InfoButton`, `InfoNotch`); navigation (`NavigationMenuItem` in three sizes, `NavigationMenuList` with each size mode and pins, `NavigationMenuStrip`, `NavigationMenu` with content in place or not); popover menu (beside a button, at the finger, at a point, a message); lists (`ScrollSettleBehavior` phases and paging, `FastScrollBar`, a `SnapshotCanvasView` sparkline in each row); gallery (`ItemGalleryView`); popups and hosts (`BusyPopup` around real SHA-256 work, `ReflectionTextView`, `TabSwipeHost`); QR share (signed payload, QR image, share popup, scanner page).
  - A2UI pages: each plays a recorded stream in `Resources/Raw/a2ui/` through `InProcessA2UITransport`, shows the sent messages (and a sendDataModel snapshot on its own line) and the live data model, and has buttons that play the agent. Basic catalog (all 18 components), functions and checks, binding and templates (append with `/people/-`), actions (event, agent function answered by the page, local function, a dialog action gate on the main thread, sendDataModel), accessibility (live region, bound description and hidden), CodeSoupCafe catalog (Icon, Tabs, ToggleTabs with the Shrink or Scroll preference, VectorCanvas with agent zoom calls), and the contact form replay through `JsonlReplayA2UITransport`.
  - The streams are generated from plain objects by a script, so every line is valid JSON. `SampleStreamTests` replays each one with the CodeSoupCafe catalog and fails on any error message or placeholder. It found one real gap (the scale text read the viewport before the canvas wrote it); the stream now seeds the fit viewport.
  - AG-UI page: `ScriptedAGUIAgent` emits real `AGUI.Abstractions` events: run started, a building status, the painted snapshot, a longer snapshot of the same activity, run finished. The Book action arrives as `forwardedProps.a2uiAction` and the agent answers with a new snapshot and a text message. The zoom button sends `callRendererFunction` as a `CUSTOM` `a2ui` event; the answer arrives as `forwardedProps.a2ui`. The page shows every event and run, and the catalog context entry. The agent's text is part of its script, like the stream text, so it stays in the agent file; this keeps the agent free of MAUI, and the test project compiles it by a link.
  - All page text is in `SampleStrings.resx` (190 strings). The `.resx` and the one-line-per-string `Designer.cs` are generated from one map, so they cannot drift.
  - `Resources/Images/sample_photo.svg` is the picture the Image and Video components use, so the sample needs no network to draw.
- 2026-11-22: Slice 5 done. `Library/CalendarPage.cs`: `CalendarView` with sample events around today, Month, Week, Day, and Today buttons, and the selected day, the last tap, and the range on screen. `SampleCalendar` makes the events and their A2UI JSON. The CodeSoupCafe catalog stream has a `Calendar` bound to `/calendar/...`; the page sends the events as agent data, and three agent buttons switch the view. The page has 204 strings now. Tests: all changed classes pass (library 106, AgentUI 70); the page compile check has 0 errors.
- 2026-11-22: Open: device checks of every page are the user's. The `Designer.cs` nullable warning (CS8669) was there before.
- 2026-11-22: The Gallery page (`Library/GalleryPage.cs`), its route, and its seven strings are removed with `ItemGalleryView` (spec 017). The string map is not in the repo, so the `.resx` and `Designer.cs` were edited by hand. Spec 017 slice 1 adds a new Gallery page on `ColumnSpanBehavior`.
- 2026-11-24: Spec 018 adds the Library page `Library/CommonControlsPage.cs` (route `CommonControls`, after Icons and buttons) and a Common controls section on the CodeSoupCafe catalog page (Chip, Stepper, ProgressBar, Loading, with two new agent buttons). The L group now has 9 pages. Device check is the user's.
