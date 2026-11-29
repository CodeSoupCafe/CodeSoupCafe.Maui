---
status: complete
created: 2026-11-23
priority: medium
tags:
- a2ui
- agent-ui
- persistence
depends_on:
- 011-a2ui-renderer-core-and-maui-host
- 012-vector-canvas-view
- 013-calendar-view
created_at: 2026-11-23T00:11:56.320609500Z
updated_at: 2026-11-24T23:56:46.407891800Z
completed_at: 2026-11-24T23:56:46.407891800Z
transitions:
- status: planned
  at: 2026-11-23T00:12:16.311369700Z
- status: in-progress
  at: 2026-11-23T00:19:30.989861400Z
- status: complete
  at: 2026-11-24T23:56:46.407891800Z
---
# Surface commit signal and snapshot - one commit per two-way edit, save and restore a surface as A2UI messages

## Overview

An app (Free Friend spec 340) must save every surface and send each user edit to its owner and to the model. Two parts are missing in the library:

- `DataModel.Subscribe` fires on every change, so a TextField fires on each key press. There is no "the user is done" signal.
- `SurfaceStore` is in memory. There is no way to save a surface and show it again after a restart.

## Design

### Commit signal

- `Surface.ValueCommitted` carries the surface id, the resolved data path, the value, and the component id.
- `Surface.WriteUserValue(path, value)` is a user edit. It sets the data model and keeps the path pending, with its value before the first change. `ComponentContext.Write` calls it.
- `Surface.Commit(path, componentId)` ends the pending edit at that path. It raises the event only when the value differs from the value before the edit. A path with no pending edit raises nothing.
- `A2UIProcessor` applies agent data through `Surface.ApplyAgentData`. It drops the pending edits on related paths first, then sets the data model, under the same lock as user edits. A null at an array index removes an item and shifts the rest, so it drops the pending edits in the whole array. An append (`-`) keeps them.
- There is no second copy of the data, so nothing can drift from the model or throw where the model write did not.
- `ComponentContext.Commit(propertyName)` resolves the bound path and calls `Surface.Commit`. It does nothing while the host applies the model to the view, or for a literal property.
- The data model still updates on each change, so bindings render as they do now.

| Component | Commit moment |
| --- | --- |
| TextField | Enter (`Entry.Completed`) or focus loss (`Unfocused`) |
| CheckBox | Each change |
| ChoicePicker | Each change |
| Slider | `DragCompleted`; a change with no drag (a screen reader step) commits at once |
| DateTimeInput | Date pick or time pick |
| Calendar | Selected date change |
| VectorCanvas | Viewport at `VectorCanvasView.InteractionEnded`; selectedElementId on change |

- `VectorCanvasView.InteractionEnded` is new. It fires when the last pointer lifts, the minimap is released, on a wheel step, or on a cancel. `ViewportChanged` comes a main-thread turn later, so the adapter writes the viewport itself before the commit.
- Tabs and ToggleTabs have no commit. Their selection is view state, not bound data (spec 011).

### Snapshot as A2UI messages

- `Surface.ToSnapshot()` returns one `createSurface` envelope with every component (sorted by id), the data model, and the metadata. `AgentToRendererEnvelope.ToJson()` writes it.
- The same surface gives the same text, so an app can skip a save with the same content hash.
- A restore is `A2UIProcessor.ProcessJsonAsync` on that text. There is no second restore path. The restored data is the agreed value, so a restore raises no commits.
- The app stores the text as an opaque payload. The library stores nothing.

## Plan

- [x] `ValueCommitted`, `Commit`, and the agreed value on `Surface`; `ApplyAgentData` in the processor.
- [x] `ComponentContext.Commit`, called by each two-way adapter at its commit moment.
- [x] `VectorCanvasView.InteractionEnded`.
- [x] `Surface.ToSnapshot()` and `AgentToRendererEnvelope.ToJson()`.
- [x] Showcase: every A2UI page (`A2UIStreamPage`) shows a "Saved edits" log, one line for each `ValueCommitted`, above the message log. A Restore button saves the surface as its snapshot text, drops the session, and shows the surface again from that text in a new session.

## Test

- [x] Core (`SurfaceCommitTests`): one commit for a changed value; none for no change, a repeat, or typing back the agent value; typing survives an agent update on another path; an agent update of the path is the new baseline; snapshot round trip; same snapshot text twice; a restored surface raises no commits; nested template resolves the inner path against the item.
- [x] Host (`SurfaceRendererTests`): TextField commits on Enter, not on each key; CheckBox commits once; agent data shows in the control with no commit; Slider commits on release only, and at once with no drag; date pick commits; a template row commits its item path.
- [x] Device check (user): in the showcase, leave a text field, end a canvas gesture, then tap Restore. Each edit adds one line to "Saved edits", and Restore shows the same surface and data.

## Notes

- 2026-11-22: Spec created for Free Friend spec 340 (every surface is saved and editable). Facts checked: `DataModel.Subscribe(pointer, onChanged)` and `DataModel.Snapshot()` exist; `SurfaceStore` has only `SurfaceCreated` and `SurfaceDeleted`; `sendDataModel` adds a snapshot only to an action.
- 2026-11-22: Built. The snapshot is one `createSurface` envelope instead of three messages, because `createSurface` already carries components and the data model. Tabs and ToggleTabs dropped from the table (view state). Filtered tests: Core 60 passed (SurfaceCommitTests, ProcessorTests, DataModelTests, ProtocolMessageTests); AgentUI 56 passed (SurfaceRendererTests, CalendarAdapterTests, CodeSoupCafeCatalogTests). The showcase commit log is not done.
- 2026-11-22: Code review fixes. The baseline is now an agent-only copy plus a map of committed values, under one lock with the data model write. That fixes an agent append (`/tasks/-`) that was missing from the baseline, a race that could report the agent's own value as a user commit, and a commit that could throw when the baseline and the model had different shapes. New tests: append, removal, root update, snapshot catalog, flag and metadata. Core 64 passed; AgentUI 56 passed.
- 2026-11-22: Second review. The agent copy could still throw after the model write, lag behind subscribers, miss a parent-and-child commit, and keep stale entries after an array removal. Replaced the agent copy and the commit map with pending edits (`WriteUserValue`), so no second copy exists. Showcase fixes: the old session's `SurfaceCreated` is removed, an old stream stops after Restore or Restart, and the surface watch runs on the UI thread. New tests: append keeps typing in another row, a removal drops pending edits in the shifted array, parent and child commits. Core 67 passed; AgentUI 56 passed. The sample is not compiled by any test; the user builds it.
- Known, not fixed (low): a trackpad wheel gives one viewport commit for each step; a handler that throws in `ValueCommitted` surfaces as a UI exception; a missing `DragCompleted` holds later slider commits until the next drag; a TextField swapped by a variant change during an update loses its focus-loss commit; a canvas gesture cut off by a document change ends with no `InteractionEnded`.

## Follow-up: one debounced save and the save state (Free Friend spec 340, 2026-11-23)

User decision: every key press and every commit go through the same debounced save. The save runs once, one delay after the last action. A small spinner shows under the edited control while it saves, then "Saved" in small text ("Not saved" when the save fails).

- `Surface.UserValueWritten` is raised for each user edit, with the rendered instance key (`ComponentContext.Key`) and a view-state flag. `ComponentContext.WriteViewState` marks view state; the canvas viewport uses it.
- `SurfaceAutoSave` (Core): one per surface. Each edit and each commit restarts one delay. The app gives the save delegate, which gets each edited path with its value at the save and its view-state flag. One save at a time. A failed save is logged, shows "Not saved", and its edits wait for the next save. `FlushAsync` saves at once; `DisposeAsync` saves the edits that wait. The timer runs only after an edit.
- `Surface.SetSaveState` and `SaveStateOf`: the save state of each instance that edited. `ISaveStateView` (AgentUI): the renderer calls `ShowSaveState` after each create and update, and redraws only the instances whose state changed.
- `SaveStateIndicator` sits under the check message of the five basic editable views (CheckBox, TextField, Slider, DateTimeInput, ChoicePicker). Strings `SaveStateSaving`, `SaveStateSaved`, `SaveStateNotSaved` in `GlobalStrings`.
- Not in this step: the Calendar and the canvas element selection show no indicator yet (their views have no message row).
- Tests: `SurfaceAutoSaveTests` (12, with `FakeTimeProvider` from Microsoft.Extensions.TimeProvider.Testing 10.11.1); two new `SurfaceRendererTests`. Filtered runs: Core 41 passed (`SurfaceAutoSaveTests`, `SurfaceCommitTests`, `ReadOnlySurfaceTests`); AgentUI 72 passed (`SurfaceRendererTests`, `CalendarAdapterTests`, `CodeSoupCafeCatalogTests`).
- Review fixes (code-reviewer-agent, 2026-11-23): a cancel thrown by the save delegate itself is a failure ("Not saved", logged), not a stop; a real stop (the caller's token) keeps the edits, shows Saving, and starts the delay again. `FlushAsync` and `DisposeAsync` throw a failed save, so the app knows the data was not saved. The timer stops only after the save holds the gate. Every save-state change runs under the auto-save lock, so a late "Saved" cannot overwrite a newer "Saving". An edit after dispose is logged as an error. The renderer shows a save-state change on `ISaveStateView` views only, with no adapter update, so a canvas gesture draws nothing extra. While saving, the indicator shows only the spinner (its screen reader text is "Saving"); then "Saved" or "Not saved". New tests: delegate cancel, failed flush, failed dispose, stopped flush. Filtered runs: Core 45 passed; AgentUI 72 passed.
- Known (low): `Surface` keeps the save state of a template row key after the row is gone; a new row with the same key shows the old state until it edits.
- 2026-11-24: Device checks done (user). All checks of this spec pass.
