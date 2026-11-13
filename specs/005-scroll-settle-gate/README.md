---
status: in-progress
created: 2026-11-12
priority: high
tags:
- scrolling
- collectionview
- paging
depends_on:
- 002-library-baseline
parent: 001-shared-ui-extraction
created_at: 2026-11-12T21:48:24.021508500Z
updated_at: 2026-11-12T22:12:54.767592100Z
transitions:
- status: planned
  at: 2026-11-12T21:48:30.207627300Z
- status: in-progress
  at: 2026-11-12T22:12:54.767592100Z
---
# Scroll settle gate for CollectionView - fast scroll and infinite scroll

## Problem

Both apps need the same rule: while a list moves, nothing changes the list and nothing starts heavy work. burn-calc does this with fixed `Throttle` timers and a global broadcast. free-friend measures real scroll movement (`ScrollSettleDetector`), but before spec 324 it applied the gate to waveform loads only.

## Source

- `free-friend/app/Pages/ScrollSettleDetector.cs`, after the free-friend spec 324 fix.
- The settle-time edge check from spec 324 Phase 2. It replaces `RemainingItemsThreshold`.

## Design

- `ScrollSettleBehavior : Behavior<ItemsView>`. It attaches to `Scrolled` and exposes `IObservable<ScrollPhase>` (`Moving = 1`, `Settled = 2`) and the visible range at the last settle.
- `IsMoving` is a bindable read-only property, so ViewModels can bind to it and pause work.
- `EdgeThreshold` (int) and `LoadOlderCommand` / `LoadNewerCommand`. At a settle near an edge, the behavior runs the command once. This is the one infinite-scroll path for both apps.
- `SettledRange` carries the visible range, so an app can load per-row data (waveforms, chart tiles) for that range only.
- No timers on work. The poll that samples the scroll offset stops when the list settles, so nothing runs while the list is idle.

## Plan

- [x] Port the detector and wrap it in the behavior.
- [x] Unit tests: one `Moving` per gesture and one `Settled`; an edge command runs once per settle at the edge; `Stop` on unload discards a settle that is still pending.
- [x] README usage example for a CollectionView with paging.

## Progress (2026-11-12)

- The user chose to build this before free-friend spec 324 ships. The detector is the current free-friend version. The settle-time edge check comes from the spec 324 Phase 2 plan, not from shipped free-friend code.
- Files: `Behaviors/ScrollSettleDetector.cs` (internal), `Behaviors/ScrollSettleBehavior.cs`, `Models/ScrollPhase.cs`, `Models/VisibleRange.cs`.
- `ScrollSettleBehavior : Behavior<ItemsView>`:
  - `IsMoving` is a read-only bindable property. `Phases` is an `IObservable<ScrollPhase>` (System.Reactive `Subject`). `SettledRange` is the visible range at the last settle.
  - At a settle, `LoadNewerCommand` runs when the first visible index is `EdgeThreshold` or less. `LoadOlderCommand` runs when the last visible index is `count - 1 - EdgeThreshold` or more. Both check `CanExecute`.
  - The behavior copies the list's `BindingContext` and follows its changes, because a MAUI behavior does not inherit it.
  - `Unloaded` and detach stop the detector. A pending settle is dropped, no edge command runs, and `IsMoving` goes back to false.
  - The detector gets `VerticalOffset + HorizontalOffset`, so it works for a vertical or a horizontal list.
  - `ScrollSettleBehavior.FindFor(element)` finds the gate of the nearest list up the tree. `SnapshotCanvasView` (spec 004) uses it.
- Tests: `ScrollSettleBehaviorTests` (9) pass. A `ManualDispatcher` ticks the poll timer by hand. The tests also check that no timer runs after the settle.
- README: the root `README.md` has the paging example.
