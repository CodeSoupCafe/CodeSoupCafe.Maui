---
status: planned
created: 2026-11-23
priority: medium
tags:
- a2ui
- agent-ui
depends_on:
- 015-surface-commit-signal-and-snapshot
- 011-a2ui-renderer-core-and-maui-host
created_at: 2026-11-23T01:23:25.533406700Z
updated_at: 2026-11-23T01:23:59.149550600Z
transitions:
- status: planned
  at: 2026-11-23T01:23:59.149550600Z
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

- [ ] `Surface.IsReadOnly` and `ReadOnlyChanged`.
- [ ] `ComponentContext` guards on `Write`, `Commit`, and `RunAction`.
- [ ] Read-only view in each input adapter, and the screen reader text.
- [ ] Showcase: a "Read only" switch on each A2UI page.

## Test

- [ ] A read-only surface raises no commit and sends no action, for each two-way adapter and Button.
- [ ] Agent data updates still show on a read-only surface.
- [ ] A change of `IsReadOnly` renders the surface again.
- [ ] TextField keeps its text and is `IsReadOnly`.

## Open questions

1. Closed (user, 2026-11-22): read-only keeps viewing. It blocks data writes and `event` actions, which go to the agent. It keeps renderer functions that only view, such as `openUrl`, opening a `Modal`, and full screen, when the catalog marks the function as viewing. Free Friend source cards (app spec 337) need this: a read-only card still expands, maximizes, and opens the original page.
2. A single read-only control. Is read-only also needed on one component, for example one fixed field in an editable form? The proposal is surface-level only for now.

## Notes

- 2026-11-22: Spec 018 adds `Chip`, `Stepper`, `ProgressBar`, and `Loading`. Each one has a read-only view by this spec: `Chip` and `Stepper` take no input, and the other two are display only.
- 2026-11-22: Spec created at the user's request: a read-only mode where nothing can be changed, for results from other sources that only represent the object. Fact checked: no read-only or enabled property exists in the library; only `@checks` disables a button.
