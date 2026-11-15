---
status: in-progress
created: 2026-11-15
priority: medium
tags:
- ui
- scrolling
- collectionview
depends_on:
- 005-scroll-settle-gate
created_at: 2026-11-15T03:54:23.058472100Z
updated_at: 2026-11-15T04:01:47.168763700Z
transitions:
- status: planned
  at: 2026-11-15T04:01:46.869721800Z
- status: in-progress
  at: 2026-11-15T04:01:47.168763700Z
---
# Fast scroll bar - drag thumb, key bubble, A-Z index, shared list helpers

> **Status**: draft · **Priority**: medium · **Created**: 2026-11-15

## Overview

free-friend has a date fast-scroller on its recordings list (free-friend spec 321, `DateScrubber`). The user wants the same fast scroll on the free-friend Marketplace (agent gallery), sorted A-Z. The control and the list helpers around it move into CodeSoupCafe.Maui, so every app shares one copy.

## Design

### `FastScrollBar` (Controls)

- The free-friend `DateScrubber`, moved as is. It sits over a list's right edge. Only its touch strip takes touches.
- It knows nothing about rows. It reports a thumb fraction: 0 is the first row, 1 is the last row.
- API: `ShowAt(fraction)`, `HideSoon()`, `SetBubbleText(text)`, `IsDragging`, and the events `DragStarted`, `DragMoved(fraction)`, `DragCompleted(fraction)`.
- Colors come from theme styles: `CscFastScrollTrackStyle`, `CscFastScrollThumbStyle`, `CscFastScrollBubbleStyle`, `CscFastScrollBubbleLabelStyle`. The thumb and bubble use `CscAccentLight` / `CscAccentDark`.

### `SortedKeyIndex` (Collections)

- A pure map over one bubble key per row, in list order (for example "A", "A", "B").
- `RowAt(fraction)` and `FractionAt(row)` map between the thumb and a row.
- `KeyAt(row)` gives the bubble text. `FirstRowOfRun(row)` gives the first row of the key run that holds the row. A release jumps there, so "B" lands on the first "B" row.
- `LetterOf(title)` gives the A-Z key: the first letter, without its accent, in upper case. Leading symbols are skipped. A digit or no letter gives "#".

### `ItemGalleryView` fast scroll

- `IsFastScrollEnabled` (default false) and `FastScrollMinimumItemCount` (default 20).
- `ItemGalleryViewModel.FastScrollIndex` is built again each time the items sort. A sort by `Title` gives `LetterOf` keys. A sort by `DateCreated` or `DateUpdated` gives the local day ("MMM d, yyyy").
- One `FastScrollBar` covers both the list mode and the grid mode. A `ScrollSettleDetector` per mode hides the bar after the list settles.

### `TitleBarSearchPlacement` (Controls)

- The free-friend search box placement, moved as is. The search box sits in the title bar on a wide page and in its own row on a phone. The row slides away on a scroll down and back on a scroll up.
- The wide-page width is a constructor parameter, so the class needs no app breakpoints.

### free-friend adoption

- Conversations: `DateScrubber` becomes `FastScrollBar`. The date mapping stays in the page (`ConversationTimeline`).
- Marketplace: a `FastScrollBar` over the agent grid. `GalleryViewModel.AgentNameIndex` is built in the same pass that fills `Agents`. The bar shows only when there are 20 agents or more.
- `TitleBarSearchPlacement` comes from the library. The app passes `ColumnBreakpoints.TwoColumnMinWidth`.

## Plan

- [x] `SortedKeyIndex` + unit tests
- [x] `FastScrollBar` + theme styles
- [x] `TitleBarSearchPlacement` moved, width as a parameter
- [x] `ItemGalleryView` fast scroll + `ItemGalleryViewModel.FastScrollIndex`
- [x] Version 3.0.17
- [x] free-friend: Conversations and Marketplace use `FastScrollBar`; remove `DateScrubber` and the app `TitleBarSearchPlacement`

## Test

- [x] `SortedKeyIndex`: fraction-to-row ends, row-to-fraction, run starts, `LetterOf` for accents, digits, symbols, and empty text.
- [x] `ItemGalleryViewModel.FastScrollIndex`: title keys after a title sort, day keys after a date sort.
- [ ] free-friend `GalleryViewModelTests` (`AgentNameIndex_*`): run after 3.0.17 is in the local feed.
- [ ] Device (user): Marketplace drag shows the letter and a release lands on the first agent with that letter. Conversations works as before.

## Progress (2026-11-14)

- CSC: 19 filtered tests pass (`SortedKeyIndexTests`, `ItemGalleryViewModelFastScrollTests`).
- free-friend uses alias directives for `FastScrollBar`, `TitleBarSearchPlacement`, and `SortedKeyIndex`. The app still has its own `ScrollSettleDetector`, `ActionMenuOverlay`, `SvgButton`, and `ObservableRangeCollection` (spec 006), so a namespace `using` would make those names ambiguous.
- In dark mode the thumb and bubble now use `CscAccentDark` (#0A84FF). Before, they used the app `Primary` (#007AFF) in both themes.

## Notes

- A tap on a letter rail was considered. The user chose the thumb and bubble only, the same as Conversations.
