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
- Load pacing (2026-11-25). Rows hand their heavy load to `RequestLoad(item, load)`. The behavior holds the loads while the list moves, drops rows that left the screen at the settle, and starts the rest in visual order: at most half the visible rows at once, one new start per 80 ms. The view model keeps the result; a row with data does not ask again. This is on for every list.
- A page read outranks the row loads (2026-11-25, hold-only since 2026-11-26). At a settle, the paging command runs before the first row load starts. `IsPaging` (bindable bool) is the app's "a page read runs" flag. While it is true, no new row load starts. A running row load goes on; the gate does not cancel it for a page.
- Slower scrolling holds the gate. Any movement of 1 px or more per tick counts as moving; a settle needs three quiet ticks (about 240 ms). A fling (over 140 px per tick) raises `FastScroll` once and settles only after ten slow ticks (about 800 ms), the same rule free-friend ships.

## Plan

- [x] Port the detector and wrap it in the behavior.
- [x] Unit tests: one `Moving` per gesture and one `Settled`; an edge command runs once per settle at the edge; `Stop` on unload discards a settle that is still pending.
- [x] README usage example for a CollectionView with paging.
- [x] Slower-scroll gate and fling rule in the detector; `FastScroll` phase.
- [x] `LoadPacer` behind `RequestLoad`; `SnapshotCanvasView` takes its paced turn at the settle.
- [x] One token per row (2026-11-25): `LoadPacer` gives each load its own `CancellationTokenSource`. A settle that finds a loading row outside the range cancels it; `Stop` cancels every waiting and running row; `Finish` disposes the source once the load is over. The cancel loop works on a snapshot, because a load can finish inline and start the next row. Tests: a running row that leaves the screen sees its token cancel and its task cancels; a row still on screen keeps its token; detach cancels the running token; inline-finishing cancels let the next rows start (54 in the filtered run).
- [x] Adopt in free-friend (spec 006, 2026-11-25): both Conversations lists, the gallery, the model picker and the transcript lines carry the behavior; `ConversationPlaybackView` asks the gate for its waveform; the app's detector, sweep, `RemainingItemsThreshold` paging and waveform cancel API are gone.
- [x] A page read outranks the row loads (2026-11-25, free-friend user request): paging command first at a settle, `IsPaging` holds new row loads. The first version also cancelled and restarted running loads; that part is gone (2026-11-26, see Progress). Tests: `ScrollSettleBehaviorTests` 40 pass.
- [ ] The user does the on-device check in free-friend: at the end of the Recordings list, the next page arrives before the waveforms.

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

## Progress (2026-11-25)

- User decisions: 1 px moving threshold and three quiet ticks; the free-friend fling rule comes into the library; the pacing is on for every list, no opt-in; rows ask with `RequestLoad(item, load)` and the view model caches the completed result; cap 50 % of visible rows, 80 ms stagger.
- `Behaviors/ScrollSettleDetector.cs`: `SettleThresholdPixels` 4 to 1, `QuietTicksToSettle` 3, fling rule (`FastScrollThresholdPixels` 140, `SlowThresholdPixels` 16, `SlowTicksAfterFastScroll` 10) with an `onFastScroll` callback. `TitleBarSearchPlacement` passes an empty callback.
- `Models/ScrollPhase.cs`: `FastScroll = 3`, raised once per fling between `Moving` and `Settled`. The sample `ListsPage` prints the phase name, so it shows the new phase with no change.
- `Behaviors/LoadPacer.cs` (internal): a waiting list and an in-flight map keyed by item. `Request` dedups by item and returns one task per row. `Hold` at `Moving`. `Release` at the settle drops waiting rows whose index is outside the settled range, sorts the rest by index (unknown index last) and pumps. Cap = `ceil(0.5 × visible rows)`, at least 1; before the first settle the rows asked for so far stand in for the visible count. Every start arms one 80 ms one-shot timer, so two rows never start together and nothing ticks while the queue is empty. A finished load frees its slot and pumps. `Stop` cancels waiting tasks and the token of running loads. A faulted load faults the caller's task, so the row owner sees the error.
- `Behaviors/ScrollSettleBehavior.cs`: `RequestLoad(item, load)`. A pacer born mid-gesture starts held. `OnSettled` releases the pacer before it publishes `Settled`, so rows that ask in their `Settled` handler get the new visible count.
- `Controls/SnapshotCanvasView.cs`: a draw held by a scroll calls `RequestLoad(this, ...)` at the settle, so tiles redraw one per stagger tick instead of all at once. The tile is the key, so two tiles in one row each get a turn.
- Code review fixes (same day): the stagger is armed before a load starts, so an instant load cannot start the next row in the same call; `Stop` cancels waiting and running callers and the behavior drops the pacer, so the next request after an unload gets a fresh, unheld one; the token source is cancelled but not disposed, because a running load may still register on it; rows match by reference (`ReferenceEqualityComparer`); the index lookup is built once per settle over the source, so a row inside a group has no index and is kept; `SnapshotCanvasView` skips the redraw when its turn comes after it left the tree. `TitleBarSearchPlacement` now settles with the same 1 px / 3 tick / fling rule (it passes an empty fast-scroll callback).
- Paging priority (same day, later). The free-friend user saw that the Recordings list did not load more rows until the waveforms finished, and decided: cancel the row loads so the page loads first. The user chose a bindable flag over a guess from `ICommand`, which has no "finished" signal. The user did not want a cancel at a fling.
  - `LoadPacer`: `Release` is now two steps. `Settle` drops and cancels the rows that left the screen and sorts the rest, on the indexes the range was read with; nothing starts. `Resume` starts the rows. `BeginPaging` cancels every running load and marks it to start again; `EndPaging` pumps. `Finish` puts a row that was cancelled for a page back in the waiting list at its visual place with a new token, and only when its cancelled run has ended, so a loader never sees two runs of one row. The caller's task stays open. A row that also left the screen, or a `Stop`, clears the mark, and the caller's task is cancelled as before.
  - `ScrollSettleBehavior`: `IsPaging` bindable property. `OnSettled` order is now `Settle`, edge commands, `Resume`, then the `Settled` phase. Before, the row loads started first and the edge commands ran last. A pacer born while `IsPaging` is true starts held.
  - A paging command that finishes at once (the sample `ListsPage`) needs no flag.
  - Known cost: a flag that arrives a moment after the command (free-friend sets it through `IsExecuting` on the main scheduler) lets one row load start and then cancels it.
  - Code review fixes: `BeginPaging` skips a run that is already cancelled, so a row that a settle dropped a moment before the flag arrived does not start again off screen; `OnSettled` resumes the pacer and publishes `Settled` in a `finally`, so a paging command that throws does not leave the row loads held. Five more tests cover these two cases, two rows cancelled together (visual order), two page reads while a cancelled run ends, and a page read with no row loads.
  - Tests (first 10): the paging command runs before the first row load; a command that raises the flag holds the rows of that settle; a command that adds rows at the top does not drop the rows on screen; a page read cancels a running load and starts it again when the page is in; the restart waits for the end of the cancelled run; a run that finished during the page read completes its caller; a page that ends while the list moves waits for the settle; a row cancelled for a page that left the screen does not start again; a request during a page read waits; detach during a page read cancels the caller.
- Tests: `ScrollSettleBehaviorTests` (26) pass, with `SnapshotCanvasViewTests` and `TitleBarSearchPlacementTests` (50 in the filtered run). New cases: slow drag keeps the gate closed; two quiet ticks do not settle, three do; a fling raises `FastScroll` and settles after ten slow ticks; a load asked while moving starts at the settle; visual order and one start per tick; the cap of half the visible rows and a freed slot; a row that left the screen is dropped; the same row asked twice loads once; an idle list with no settle yet paces by the rows asked for; instant, faulted and detached loads complete, fault or cancel the caller's task.

## Progress (2026-11-26)

- Device result of the first version (free-friend build 3729, Pixel 10 Pro Fold): waveforms still loaded slowly, and the app crashed twice within 1 s of a page read. 07:01:47 SIGSEGV in `libmonosgen` on a `.NET TP Worker` (the Mono GC crash family); 07:02:18 exit status 255.
- The free-friend user found on 2026-11-09 that cancelling and restarting waveform decodes during list changes triggers that crash family. The first version did exactly that on every page read.
- User decision 2026-11-26: hold only, no cancel. `BeginPaging` now only sets the hold. `RestartsAfterCancel`, `Requeue` and `PendingLoad.Renew` are gone. A row that leaves the screen is still cancelled at the settle, as before.
- Kept: the settle order (`Settle`, edge commands, `Resume`, `Settled` phase), the `finally` around the edge commands, and the hold while `IsPaging` is true.
- Tests: the restart tests are removed. New: a page read lets a running load finish with its token; a page read holds the waiting rows and starts them when the page is in; a row that leaves the screen during a page read is cancelled; detach during a page read cancels the running load. 40 pass.
