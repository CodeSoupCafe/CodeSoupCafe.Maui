---
status: planned
created: 2026-11-23
priority: medium
tags:
- ui
- collectionview
- a2ui
- gallery
depends_on:
- 005-scroll-settle-gate
- 006-adopt-in-apps
- 010-fast-scroll-bar
- 011-a2ui-renderer-core-and-maui-host
- 014-showcase-sample
created_at: 2026-11-23T01:40:57.871959200Z
updated_at: 2026-11-23T01:40:57.871959200Z
---

# Column span behavior and A2UI Gallery - a CollectionView grid whose column count follows its width

## Problem

Each app sets the column count of its grids with its own code:

- SurfaceBurnCalc `ChartListViewAdapter.CalculateItemWidth`: `Span = Math.Clamp(Convert.ToInt32(width / 200), 1, 99)` on the `AdMobContainer` width. A second column comes at 300, then one more every 200. SBC also keeps a second `CollectionView` for a row list mode.
- free-friend `GalleryView.OnSizeAllocated`: 1 column under 500 (`ColumnBreakpoints.TwoColumnMinWidth`), 2 under 900 (`ThreeColumnMinWidth`), then 3. `AgentOutputGroupsPage` uses the same breakpoints for `ColumnCount`, which sets its own column widths (not a `CollectionView` grid).

No single `width / tileWidth` value gives both: SBC steps by 200 from 300; free-friend steps by 400 from 500.

A2UI has no gallery. The basic `List` is a `ScrollView` around a `StackLayout`, so it makes every child and suits only short lists.

## Goal

One small behavior that sets `GridItemsLayout.Span` from the width of a `CollectionView`. Each app keeps its column breakpoints exactly. Apps keep their own item templates and page parts. A library A2UI `Gallery` component uses the same behavior.

## Non-goals

- No gallery control. The behavior does not bundle search, sort, refresh, fast scroll, paging, or item menus. A page adds the parts it needs: `RefreshView`, `ScrollSettleBehavior`, `TitleBarSearchPlacement`, `FastScrollBar`, `ActionMenuOverlay`, `RemainingItemsThreshold`.
- No change to `NavigationMenu` or `NavigationMenuList`. They show a few links in Compact, Row, or Card size with pins and the strip animation. That is a different purpose.
- No list and grid toggle. One column is the list look.
- No change to the basic A2UI `List`.

## Design

### ColumnSpanBehavior

- `Behaviors/ColumnSpanBehavior.cs`, a `Behavior<CollectionView>`.
- Properties:
  - `TwoColumnWidth` (double, more than 0): the width where the second column comes.
  - `ColumnWidth` (double, more than 0): the width each further column needs.
  - `MaxColumns` (int, 0 means no limit).
- Rule: under `TwoColumnWidth` the span is 1. From it, `Span = 2 + Floor((width - TwoColumnWidth) / ColumnWidth)`, capped by `MaxColumns`.
- The width is the `CollectionView` width. It runs on `SizeChanged` and on a property change, and sets `Span` only when the value changes. No timer and no throttle: a size change is the event.
- It needs a vertical `GridItemsLayout`. Another layout or a value of 0 or less logs an error with `ILogger` and does nothing (zero fallback).
- The rule is a static method, `ColumnSpanBehavior.SpanFor(width, twoColumnWidth, columnWidth, maxColumns)`, so tests need no view, and a page that is not a `CollectionView` grid can call it.

The values that keep each app as it is:

| App | Measures now | `TwoColumnWidth` | `ColumnWidth` | `MaxColumns` |
| --- | --- | --- | --- | --- |
| SBC home grid | `AdMobContainer`; the grid has a 10 margin each side | 280 (300 less the margins) | 200 | 0 |
| free-friend Marketplace | `GalleryView` | 500 | 400 | 3 |
| free-friend Agents output | the page (calls `SpanFor`) | 500 | 400 | 3 |

Each slice checks that the measured width matches the table before it moves. The one known difference: SBC uses `Convert.ToInt32`, which rounds half to even, so at an exact container width of 500, 900, 1300 (grid 480, 880, 1280) SBC gives one column less than the rule. Between those single points the two agree.

### A2UI Gallery (library catalog)

- `Catalog/Library/GalleryAdapter.cs`, component `Gallery` in `codesoupcafe.maui/1.0`.
- A `CollectionView` with a `GridItemsLayout` and `ColumnSpanBehavior`, so the items are virtualized.
- Properties: `children` in the same shape as the basic `List` (explicit ids, or a template over a data path), `twoColumnWidth` and `columnWidth` (numbers, defaults in `LibraryTheme`), `maxColumns` (number, default 0), `weight`.
- A value of 0 or less is reported as `VALIDATION_FAILED`, and the default applies.

## Slices

1. **Behavior.** `ColumnSpanBehavior`, `SpanFor`, and their tests. A sample Gallery page on the showcase: a `CollectionView` of tiles, the behavior, and a readout of width and span.
2. **A2UI Gallery.** The adapter, its schema, catalog registration, and tests. A sample stream on the Library catalog page.
3. **SurfaceBurnCalc.** The home grid gets the behavior (280, 200). Remove `CalculateItemWidth`, its throttle, the `ChartListViewAdapterChangeGridColumnDelay` constant, the row list `CollectionView` and its `RefreshView`, and the list and grid toggle (`IsGridMode`). The search layer and the sort row stay; search is how a user finds a chart.
4. **free-friend.** `GalleryView` gets the behavior (500, 400, 3) in place of its `OnSizeAllocated` switch. `AgentOutputGroupsPage` sets `ColumnCount` from `SpanFor` with the same values. `ColumnBreakpoints` stays for its other uses (side panel, title bar search), and both values come from it.

## Test plan

- `SpanFor`: width 0 gives 1; under `TwoColumnWidth` gives 1; at it gives 2; each further `ColumnWidth` adds 1; `MaxColumns` caps; `MaxColumns` 0 has no cap.
- The SBC and free-friend rows of the table: the breakpoints come out as today (SBC 280, 480, 680; free-friend 500, 900, cap 3).
- The behavior sets `Span` on a size change and on a property change, and does not set it again when the value is the same.
- A non-grid layout or a bad value logs and leaves the layout as it is.
- `GalleryAdapter`: explicit children, template children, defaults, a bad value, the schema in the catalog.
- Device checks (user): SBC home grid on phone, tablet, and rotation; free-friend Marketplace and Agents output on a fold.

## Progress

- 2026-11-22: Spec created at the user's request. Decisions: two controls for two purposes; the gallery is a behavior on `CollectionView`, not a control; `NavigationMenu` does not change.
- 2026-11-22: `ItemGalleryView` removed at the user's request (no app used it): `Controls/ItemGalleryView.xaml(.cs)`, `ViewModels/ItemGalleryViewModel.cs` (with `ItemSelectedEventArgs`), `tests/.../ItemGalleryViewModelFastScrollTests.cs`, the sample `GalleryPage` with its route and seven strings, the README section, and the mention in `Documentation/NuGetPackageSetup.md`. Specs 002, 003, 008, 010, and 014 still name it in their history.
- 2026-11-22: The helpers that only `ItemGalleryView` used are removed at the user's request: `Behaviors/ItemAppearingBehavior.cs`, `Models/ISortable.cs`, `Models/IDateNow.cs`, `Models/ItemState.cs`, `Models/SortOrder.cs`, `Models/SortProperty.cs`, and in `Infrastructure/Messaging/GlobalMessagingCenter.cs` the `ImageLoadingState` class, the `ImageLoadingType` enum, and the `AppMessageStateType.ImageLoadingState` member. SBC and free-friend have their own `ISortable`, `IDateNow`, `SortOrder`, and `SortProperty` and do not import the library ones. Kept, still used: `SortedKeyIndex` (free-friend `GalleryViewModel`), `NotifyPropertyChanged` (in-app purchasing, SBC), `KeyEqualityComparer` (`ObservableRangeCollection`), `GlobalBroadcaster` with `ThreadMonitorState` and `ParallaxScrollState` (SBC). Filtered tests pass (53).
- 2026-11-22: User decisions: keep each app's breakpoints exactly (no single value fits both, so the rule has two widths); remove the SBC row list mode, because search covers it.
