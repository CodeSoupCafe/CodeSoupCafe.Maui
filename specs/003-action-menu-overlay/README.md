---
status: in-progress
created: 2026-11-12
priority: high
tags:
- menu
- ui
- orientation
depends_on:
- 002-library-baseline
parent: 001-shared-ui-extraction
created_at: 2026-11-12T21:48:23.458708400Z
updated_at: 2026-11-12T22:12:54.593221700Z
transitions:
- status: planned
  at: 2026-11-12T21:48:29.569043200Z
- status: in-progress
  at: 2026-11-12T22:12:54.593221700Z
---
# Shared popover menu - free-friend look, correct place after rotation or resize

## Problem

There are three menus: burn-calc `MoreMenuNavigation` (ListView in a Frame, custom drop-over), the unfinished `ContextMenuBehavior` here (MenuFlyout, "needs visible control"), and free-friend `ActionMenuOverlay` (spec 290). The user chose the free-friend look.

`ActionMenuOverlay` sets its position once, when it opens. After a rotation, a split-screen change, a foldable unfold, or a window resize, the menu stays at the old position and can be off screen or away from its anchor.

## Source

`free-friend/app/Components/ActionMenuOverlay.xaml(.cs)` and `ActionMenuItem.cs`. Keep the public API: `Open(anchor, items, context)`, `Open(TappedEventArgs, anchor, items, context)`, `Open(Point, anchor, items, context)`, `Close()`, `Closed`, `FindFor(element)`, and closing on a backdrop tap, a backdrop drag, or the page `Disappearing`.

## Design

- Keep what the menu was opened with: the anchor (weak reference), how it was opened (`MenuPlacement` enum: `AnchorEdge = 1`, `TouchPoint = 2`), and for a touch the point in anchor units.
- Subscribe to the root `SizeChanged` while the menu is open, and remove the handler when it closes. On a change, call `Dispatcher.Dispatch` so the layout pass finishes first, then run the same `Place(...)` path again. Do not add a second placement path.
- Close instead of moving when the anchor has no handler, or when the anchor's `BindingContext` changed after the menu opened (a recycled CollectionView cell). The user approved this rule on 2026-11-12.
- Icon slot: `ActionMenuItem.IconSource` draws through the shared SVG icon (spec 004). Colors come from the spec 002 theme keys.
- Keep the per-platform `GetWindowPosition` (Android, Windows, iOS/MacCatalyst). The library is multi-targeted.

## Plan

- [x] Port the overlay and the item into `Controls/` with namespace `CodeSoupCafe.Maui.Controls`.
- [x] Add placement memory and the move on resize.
- [x] Unit tests for the placement math, pulled out as pure functions: fits below, flips above, clamps at the edges, and a new root size moves the menu inside the bounds.
- [x] Mark `ContextMenuBehavior` and the `CodeSoupCafe.MoreMenu/` folder as replaced. Ask the user before removal.
- [x] Move `ItemGalleryView` to the shared menu. Archive `ContextMenuBehavior` and `GalleryContextCommand`.
- [ ] The user checks on the device: open the menu, rotate, unfold, and resize the window on Windows.

## Progress (2026-11-12)

- Files: `Controls/ActionMenuOverlay.xaml(.cs)`, `Controls/ActionMenuItem.cs` (with `ActionMenuClosedEventArgs`), `Controls/MenuPlacementCalculator.cs`, `Models/MenuPlacement.cs`. The public API is the same as free-friend.
- Placement memory: every `Open` goes through `Show(...)`. It keeps a weak reference to the anchor, the `MenuPlacement`, and the point in anchor units. A tap is read against the root, as before, and converted to anchor units. So the first placement is the same as in free-friend.
- One placement path: `Place()` runs on open and again after the root `SizeChanged` (through `Dispatcher.Dispatch`). The handler is added on open and removed on close and on unload. If the root is not laid out at open, the menu shows at the top, and the first size change places it.
- Change from the design: the recycled-cell check compares the anchor's `BindingContext` with the value recorded at open, not with `Context`. free-friend passes the anchor itself as `Context` for header menus (`ConversationsPage`, `LiveDialogPage`, `AgentOutputGroupsPage`). With the first rule those menus would close on every rotation. The new rule still closes the menu when a recycled cell shows another row.
- Theme: the menu border, the label, and the icon use `CscActionMenuStyle`, `CscActionMenuLabelStyle`, and `CscIconButtonStyle` through `DynamicResource`.
- The MoreMenu folder is in `archive/` (spec 002).
- Tests: `MenuPlacementCalculatorTests` (8 tests) pass.

### Gallery menu (2026-11-12, user decisions)

- The user chose: a "more" button on each row and card opens the menu. `ItemContextCommands` takes `ActionMenuItem`.
- `ItemGalleryView.ItemContextCommands` is now `IReadOnlyList<ActionMenuItem>`. When the menu opens, the gallery copies each row with the tapped item as `CommandParameter`.
- New `MoreIconSource` property: the app gives the SVG path in its package. The library ships no SVG files. `HasItemMenu` shows the button only when there are rows.
- List mode: the button is in a third column of the built-in row. Grid mode: the button sits on the top-right corner of the card.
- The menu opens in the page's shared overlay through `ActionMenuOverlay.FindFor(this)`, the same as free-friend `GalleryView`. A second tap on the same item closes the menu. If the page has no overlay, the gallery logs an error and opens nothing.
- `ContextMenuBehavior` and `GalleryContextCommand` moved to `archive/CodeSoupCafe.Maui/`. No app used them.
- The `net10.0` build passes and `MenuPlacementCalculatorTests` pass. The user checks the gallery button on the device.

### Full-width menu fix (2026-11-12)

- Bug: in SurfaceBurnCalc every menu filled the page width. The row grid used `44,*`. A star column in a Fill grid takes the full width that `MenuSize()` offers (`Root.Width`). The placement clamp then put the left edge at 0.
- Fix: the row columns are now `44,Auto`, so the menu measures to its widest label. The menu `Border` has `MaximumWidthRequest="280"`.
- Second cause, height and width: on Android, MAUI gives a Fill-aligned `ScrollView` an exact measure spec (`FillViewport`), so it measured to the whole page. The `ScrollView` is now `Start` on both axes. The page-tall menu also broke the position: it could not fit below or above, so it went to the top-left.
- Button placement (user decision 2026-11-13): `BelowAnchor` is replaced by `BesideAnchor`. The menu sits next to the button: the menu's top-left meets the button's top-right. Off the right edge it moves to the button's left side. Off the bottom, its bottom lines up with the button's bottom. It never covers the button. 9 `MenuPlacementCalculatorTests` pass.
- Button placement reversed (user decision 2026-11-23): `BesideAnchor` is replaced by `BelowAnchor`, the free-friend rule. The menu opens under the button, right edges lined up, so it grows to the left. When it does not fit below, it opens above. It stays inside the root. Reason: beside the button, menus went off the right edge in free-friend.
- free-friend behaviors taken in (2026-11-23, free-friend spec 337 slice 2): `ActionMenuClosedEventArgs.RanItem` names the row whose tap closed the menu. `Open(Point positionInAnchor, ...)` (the text selection menu) shows no backdrop and lets touches through, so the page still scrolls. The tap, button, and message forms keep the backdrop and the one-tap switch. `SvgIcon` redraws on `Loaded`, because the WinUI canvas frees its bitmap on unload.
- Bug (free-friend device, 2026-11-23): every row menu opened as an empty sliver, 280 wide and a few dp tall, and a correct-height menu could run off the screen. Cause: before their first layout pass, new rows measured to nothing on Android, so the measure held only the border and padding. That is not zero, so the fallback did not apply, and `MaximumHeightRequest` pinned the menu at that height. Fix: the height comes from the rows' laid-out heights. Before they have a size, the row estimate is used. When the new rows get their size, the menu is placed again.
- Row look (user, 2026-11-23): popover rows have no border and no space between them. `NavigationMenuList.ItemStyleKey` passes a style key to every item; the overlay uses `CscActionMenuItemStyle` and `ItemSpacing="0"`. The side panel and the tabs keep `CscMenuItemStyle`.
- One-tap switch (user decision 2026-11-13): a backdrop tap closes the menu and presses the `Button` or `SvgButton` under the tap, so another menu button opens its menu in one tap. A tap on the open menu's own button only closes it. The hit test uses `AnchorBoundsInRoot` and skips hidden views. `SvgButton.PressAsync` is internal.
- Theme: the menu follows `AppThemeBinding`. SurfaceBurnCalc now sets `UserAppTheme = AppTheme.Light`, because its native theme is light only.
- Open: repack the NuGet so SurfaceBurnCalc gets the fix. The user checks the chart menus on the device.

### Backdrop tap event (2026-11-13)

- New `BackdropTapped` event, raised with the tap position in the parent grid's units before `Close()`. It does not fire when the tap lands on a button, because that tap presses the button instead. SurfaceBurnCalc spec 006 uses it as the first tap of the tap-then-slide zoom. Library version 3.0.3.

### One layout pass, beside the button (2026-11-23)

- Bugs (free-friend device): a button menu showed empty at one place, then filled and jumped below and to the left, after a clear delay. The info button text (`OpenMessage`) stayed blank until a rotation.
- Cause: the overlay was collapsed (`IsVisible=False`) while closed. `Place` measured the new rows and text by hand while it was still collapsed. On Android that measure is wrong, and only the next real layout pass corrects it. The rows hid this with a second placement after a row `SizeChanged`. The text had no second placement, so it stayed blank until the rotation forced a layout.
- Fix: the overlay is never collapsed. Closed, the menu has `Opacity=0` and is input-transparent, and the backdrop is hidden. A close clears the rows and the text on the next dispatch, so a screen reader finds nothing.
- An open calls `InvalidateMeasure`. The overlay wraps the grid's layout manager. Right after the grid arranges the menu, `Place` reads the menu's laid-out size and moves it with `TranslationX/Y`, which needs no layout pass. The menu shows in the same pass that sizes it.
- Removed: the hand measure, `FallbackMenuWidth`, `FallbackRowHeight`, `ShowAtTop`, and the wait for a row `SizeChanged`.
- Height cap: the rows use their measured `DesiredSize`. A list longer than `MaxVisibleRows` gets its cap in one more pass and stays hidden until then. A message is capped only by the root height.
- Button placement (user decision 2026-11-23, replaces `BelowAnchor`): `BesideAnchor`. The menu's top-left meets the button's top-right. Off the right edge, the menu's top-right meets the button's top-left. Off the bottom, it slides up only as far as it must. Only when neither side has room does it go below the button, or above it. It never covers the button. A rotation runs the same rule. The touch-point menus keep `AtTouch`.
- 19 `MenuPlacementCalculatorTests` pass.
- Open: the user checks on the device: a button menu, an info button, and a rotation while each is open. Repack the NuGet for SurfaceBurnCalc.
