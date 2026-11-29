---
status: complete
created: 2026-11-23
priority: medium
tags:
- a2ui
- agent-ui
depends_on:
- 015-surface-commit-signal-and-snapshot
- 011-a2ui-renderer-core-and-maui-host
created_at: 2026-11-23T01:23:25.533406700Z
updated_at: 2026-11-24T23:56:46.495571900Z
completed_at: 2026-11-24T23:56:46.495571900Z
transitions:
- status: planned
  at: 2026-11-23T01:23:59.149550600Z
- status: in-progress
  at: 2026-11-23T02:17:29.169059600Z
- status: complete
  at: 2026-11-24T23:56:46.495571900Z
---
# Read-only surfaces - the host shows a surface that the user can view but not change

## Overview

Spec 015 makes every two-way control save the user's edits. Some results only represent an object that belongs to another source, such as a shared calendar, health data, or a web result. The user must see them in the same controls, but must not change them. The library has no read-only state today. Only `@checks` can disable a button.

## Design

### Who decides

- The host decides, not the agent. `Surface.IsReadOnly` is set by the host, for example from the tool that made the surface. No A2UI message sets it, so an agent cannot unlock a surface.
- A change raises `ReadOnlyChanged`, and every host view of the surface renders again.

### What read-only blocks

- `ComponentContext.Write` and `Commit` do nothing. `RunAction` does nothing for an `event` action, and for a function the catalog does not mark as viewing. That covers every adapter, including ones an app adds.
- A function registration gets a viewing flag. `openUrl` has it. A Modal opens and closes as view state, so it needs no flag.
- Each input shows its value in its normal look and does not take input:

| Component | Read-only view |
| --- | --- |
| TextField | `IsReadOnly` on the Entry or Editor; the text can still be selected and copied |
| CheckBox, ChoicePicker, Slider, DateTimeInput | No input (`InputTransparent`) |
| Button | Disabled, unless its action is a viewing function |
| Calendar | Shows the selected date; a tap selects nothing and runs no action |
| VectorCanvas | Element taps run no action and select nothing |

- Screen readers announce the value and "read only".

### What read-only keeps

- Viewing: scroll, list paging, Tabs and ToggleTabs, Modal open and close, media play, canvas pan and zoom. Canvas pan and zoom is not written to the data model.
- Agent updates. A read-only surface can still show live data (`updateDataModel`), for example a sensor stream.
- The snapshot (spec 015). `IsReadOnly` is not in the snapshot, because the host sets it again on restore.

## Plan

- [x] `Surface.IsReadOnly` and `ReadOnlyChanged`.
- [x] `ComponentContext` guards on `Write`, `Commit`, and `RunAction`.
- [x] Read-only view in each input adapter, and the screen reader text.
- [x] Showcase: a "Read only" switch on each A2UI page.

## Test

- [x] A read-only surface raises no commit and sends no action, for each two-way adapter and Button.
- [x] Agent data updates still show on a read-only surface.
- [x] A change of `IsReadOnly` renders the surface again.
- [x] TextField keeps its text and is `IsReadOnly`.
- [x] Device check (user): in the showcase, turn on "Read only". No input changes a value, "Saved edits" stays empty, tabs and canvas pan and zoom still work, and a screen reader says "read only" on each input.

## Open questions

1. Closed (user, 2026-11-22): read-only keeps viewing. It blocks data writes and `event` actions, which go to the agent. It keeps renderer functions that only view, such as `openUrl`, opening a `Modal`, and full screen, when the catalog marks the function as viewing. Free Friend source cards (app spec 337) need this: a read-only card still expands, maximizes, and opens the original page.
2. A single read-only control. Is read-only also needed on one component, for example one fixed field in an editable form? The proposal is surface-level only for now.

## Notes

- 2026-11-22: Built, surface level only (open question 2 stays open). `Surface.IsReadOnly` and `ReadOnlyChanged` in Core; the processor never sets it, and the snapshot leaves it out. `FunctionRegistry.Register` takes `isViewing`; `openUrl` and the canvas zoom functions are viewing. `IFunctionRegistry.IsViewing` and `ActionBuilder.IsViewing` read it. `ComponentContext.Write` does not write on a read-only surface and draws the component again from the model, so a view never shows a value the model does not hold. `Commit` does nothing. `RunAction` runs only viewing functions. The renderer draws every component again on `ReadOnlyChanged` and calls the new `IEditableView.ShowReadOnly` after each create and update. The accessibility decorator adds "read only" (library RESX `ReadOnly`, `ReadOnlyWithHintFormat`) to the hint of each editable view, after the agent's hint.
- 2026-11-22: Views. TextField sets `IsReadOnly`. CheckBox, Slider, and DateTimeInput are `InputTransparent`. ChoicePicker options are `InputTransparent`; the filter stays usable, because it only narrows what shows. Button is disabled unless its action is a viewing function. Calendar taps run no action, and a tap on a bound `selectedDate` goes back to the model value. VectorCanvas drops tap select, so a tap selects nothing and runs no action; pan and zoom still work and are not written to the data model. The showcase "Read only" switch sets the flag when each surface is created, so it holds after Restore.
- 2026-11-22: Files: `Surface.cs`, `RendererFunctions.cs`, `ActionBuilder.cs`, `ComponentContext.cs`, `SurfaceRenderer.cs`, `ComponentAdapters.cs`, `Decorators.cs`, `InputAdapters.cs`, `CalendarAdapter.cs`, `VectorCanvasAdapter.cs`, `CodeSoupCafeCatalog.cs`, `GlobalStrings.resx`, the sample `A2UIDemo.cs` and `A2UIStreamPage.cs`. Filtered tests: Core 136 passed (ReadOnlySurfaceTests is new, with SurfaceCommitTests, ActionBuilderTests, BasicFunctionTests, CatalogSchemaWriterTests, ProcessorTests); AgentUI 67 passed (SurfaceRendererTests, CalendarAdapterTests, CodeSoupCafeCatalogTests, 11 new). The sample is not compiled by any test.
- 2026-11-22: Open point, not built. A Modal whose trigger is a Button with an `event` action (as in the basic catalog stream) does not open on a read-only surface, because the Button is disabled and `ModalView` does not open from a disabled trigger. The design says both "Button disabled" and "Modal open is kept". A Modal with a non-button trigger, such as a Card, still opens. This needs a decision.
- 2026-11-22: Open point closed by open question 1 (opening a Modal is kept). `ModalView.SetTrigger` sets `ButtonView.OpensModal`. A trigger button stays enabled on a read-only surface and opens the Modal. Its own `event` action is still not sent, because `ComponentContext.RunAction` blocks it. Test: `ReadOnly_ModalTriggerButton_StaysEnabledAndSendsNoEvent`. AgentUI filtered run: 68 passed.
- 2026-11-22: Review fixes. `ButtonView.OpensModal` now comes from its parent (`Parent is ModalView`) and is checked again on each parent change, so it never goes stale when the trigger changes or the Modal goes away. A failed check still disables a trigger. A blank agent hint becomes "Read only", not ", read only". New tests: a button that is no longer the trigger is disabled again; a trigger with a failed check stays disabled. AgentUI filtered run: 70 passed.
- Not changed, noted: the Calendar and canvas keep their own read-only checks, because the spec table says a tap there runs no action at all, not even a viewing function. `IFunctionRegistry.IsViewing` and `Register(..., isViewing)` change the public API; the A2UI packages are 1.0.0 and not yet published. A pan or zoom made while read-only is written to the model at the next gesture end after unlock.
- 2026-11-22: Known, not fixed (low): a tap on a Calendar with a literal or missing `selectedDate` still highlights the day in the view; in day mode with a bound `selectedDate`, the day arrows go back to the model day; a text edit that is pending when the host turns read-only on keeps its value in the model with no commit.
- 2026-11-22: Spec 018 adds `Chip`, `Stepper`, `ProgressBar`, and `Loading`. Each one has a read-only view by this spec: `Chip` and `Stepper` take no input, and the other two are display only.
- 2026-11-22: Spec created at the user's request: a read-only mode where nothing can be changed, for results from other sources that only represent the object. Fact checked: no read-only or enabled property exists in the library; only `@checks` disables a button.
- 2026-11-24: Device checks done (user). All checks of this spec pass.
