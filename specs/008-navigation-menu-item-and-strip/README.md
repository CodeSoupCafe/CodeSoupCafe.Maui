---
status: in-progress
created: 2026-11-13
priority: high
tags:
- ui
- navigation
- menu
depends_on:
- 002-library-baseline
- 003-action-menu-overlay
- 004-svg-icon-and-snapshot-canvas
parent: 001-shared-ui-extraction
created_at: 2026-11-13T15:21:44.075370100Z
updated_at: 2026-11-13T15:31:32.422476600Z
transitions:
- status: planned
  at: 2026-11-13T15:22:11.495529400Z
- status: in-progress
  at: 2026-11-13T15:31:32.422476600Z
---
# One navigation menu item - compact bar, row list, cards, popover rows, and a swipeable strip

## Problem

Four places draw the same thing, a menu item with an icon and a title, with two data models, two item views, and two SVG renderers:

| Place | Item view today | Data | Lives in |
| --- | --- | --- | --- |
| BurnCalc flyout rows | `NavigationIcon` in `NavigationIconViewCell` | `NavigationLink` | this library |
| BurnCalc chart edit left bar | `ToolButton` (a `Button`, icon on top, 11 pt text under) | eight hand-written XAML entries | BurnCalc app |
| Popover rows (`ActionMenuOverlay`) | `SvgButton` + `Label` grid in the overlay's own template | `ActionMenuItem` | this library |
| free-friend settings tabs | `TabStrip` (text-only Buttons) with `TabSwipeHost` | `SettingsTabViewModel` | free-friend app |

Why this happened: the two library lineages landed on the same day (2026-11-12) from two sources. `ActionMenuOverlay` and `ActionMenuItem` came from free-friend under spec 003. `NavigationIcon` and `NavigationLink` came from BurnCalc under spec 006. Nobody merged them. `NavigationIcon` still draws SVG through its own `SKCanvasView` and `SvgPictureCache`, while the overlay rows use `SvgIcon` from spec 004. The user asked for one control more than once. This spec is that merge.

## Decisions (user, 2026-11-13)

- One control. One data model, one item view, one icon renderer. The popover is not a separate item; it is a host that shows the same list.
- Build it in this library first. BurnCalc adopts it. free-friend adopts later under 006, after free-friend spec 324.
- The container picks the item size from its own measured width. No device idiom checks.
- Cards that collapse into a strip: BurnCalc only, on every menu except the ultra thin chart edit bar. The chart edit bar is the same list in `Compact`, with no collapse.
- The banner stays `ReflectionTextView`. It is already shared.

## Design

### One model: `NavigationLink`

- Keep `NavigationLink`. Add `AutomationId` (from `ActionMenuItem`) and `IsSelected`.
- `IconSource` becomes a `string`: a `csc-icon:` name, an app `MauiAsset` path, or a font glyph when `Icon` is set. The `Func<Stream>` overload goes. `SvgIcon` already resolves the string forms.
- `ActionMenuItem` is removed. Its five fields all map onto `NavigationLink`.
- `LinkIconStyle` and `LinkTitleStyle` stay as the style hooks.

### One item view: `NavigationMenuItem`

- A `Border` with `Style="{DynamicResource CscMenuItemStyle}"`. Inside: `SvgIcon` (or a font `Label` when `Icon` is set) and a title `Label`. `NavigationIcon` is rewritten onto this. Its own `SKCanvasView` and `SvgPictureCache` path go, so there is one SVG renderer in the library.
- Bindable: `Link`, `Size`, `IsSelected`. A tap runs `Link.Command` with `Link.CommandParameter`.
- `NavigationMenuItemSize`, explicit values: `Compact = 0` (icon over caption, fixed 68 wide), `Row = 1` (icon left, title right, fills width), `Card = 2` (thumb-sized square, icon over title, min 96 x 96).
- Theme keys in `CodeSoupCafeTheme`: `CscMenuItemStyle`, `CscMenuItemSelectedStyle`, `CscMenuItemCaptionStyle`, `CscMenuItemTitleStyle`. The popover keeps `CscActionMenuStyle` for its outer Border only.

### One list: `NavigationMenuList`

- `BindableLayout` over `Items` (`IEnumerable<NavigationLink>`), vertical stack in a `ScrollView`.
- Bindable: `Items`, `SelectedItem`, `SizeMode` (`Auto`, or a fixed `NavigationMenuItemSize`), `CompactMaxWidth` (default 96), `CardMinWidth` (default 360).
- `Auto`: the list measures its own width. Under `CompactMaxWidth` every item is `Compact`. Over `CardMinWidth` the items wrap as `Card` in a `FlexLayout`. Between, `Row`.
- Used by: the chart edit bar (`SizeMode="Compact"`), the flyout, and the popover.

### The popover: `ActionMenuOverlay` becomes a host

- Keeps: `FindFor`, the three `Open` overloads, `Close`, `Closed`, `BackdropTapped`, `MenuPlacementCalculator`, the backdrop, the rotation and resize re-place.
- Loses: its own item `DataTemplate`. Its content is one `NavigationMenuList` with `SizeMode="Row"`.
- `Items` and `Open` take `IReadOnlyList<NavigationLink>`.

### The strip: `NavigationMenuStrip`

- The same `NavigationMenuItem` in a horizontal `ScrollView`, `Spacing 4`, left and right chevrons when the content is wider than the view (from free-friend `TabStrip`).
- Bindable: `Items`, `SelectedItem` (two-way), `SizeMode` (`Compact` or `Card`).
- `TabSwipeHost` moves to the library as it is, with its Android handler. A swipe left or right on the content changes `SelectedItem`.

### The switch: `NavigationMenu`

- Bindable: `Items`, `SelectedItem`, `Header` (a `View`, the banner), `IsCollapsed`.
- No selection: `Header` on top, `NavigationMenuList` in `Auto` under it.
- A selection sets `IsCollapsed`. The list is replaced by a `NavigationMenuStrip` at the top with the same `Items`, scrolled to the selected item. Page content shows under it.
- The chart edit bar does not use `NavigationMenu`. It uses `NavigationMenuList` with `SizeMode="Compact"` directly. The switch lives only where the switch happens.

## Plan

1. Library: `NavigationLink` gets `AutomationId`, `IsSelected`, string `IconSource`. `ActionMenuItem` removed. `ItemGalleryView` builds `NavigationLink`.
2. Library: `NavigationMenuItemSize`, `NavigationMenuItem`, theme keys. `NavigationIcon` becomes a thin alias or is removed; `NavigationIconView` and `NavigationIconViewCell` are removed. `SvgPictureCache` goes if nothing else uses it (check `ReflectionTextView` first; it does).
3. Library: `NavigationMenuList` with `Auto` sizing. Tests: width under `CompactMaxWidth` gives `Compact`, over `CardMinWidth` gives `Card`, between gives `Row`.
4. Library: `ActionMenuOverlay` hosts a `NavigationMenuList`. `MenuPlacementCalculatorTests` stay green.
5. Library: `NavigationMenuStrip` and `TabSwipeHost` (with `TabSwipeGestureTests`) moved in.
6. Library: `NavigationMenu` switch. Test: a selection sets `IsCollapsed` and the strip gets the same `Items`.
7. Bump one patch step, pack to `LocalNuGetPackages`.
8. BurnCalc: `ChartView.xaml.cs` (5 lists) and `ChartViewToolbar.xaml.cs` (2 lists) build `NavigationLink` instead of `ActionMenuItem`. `ChartViewToolbar` XAML becomes one `NavigationMenuList` in `Compact`. `ToolButton` and its App.xaml style removed.
9. BurnCalc: `NavigationView` uses `NavigationMenuList` in `Auto` under the `ReflectionTextView` banner. The `ListView`, `DataTemplateTyped`, and `ItemSelected` handler removed. The 10 `NavigationLink` builds stay. `NavigationMenu` waits for a page that owns menu and content (see Progress).
10. User checks on the Z Fold 3: cover screen (Compact bar, Row flyout, Row popover), inner screen (Card flyout, collapse to strip, swipe), rotation with the strip open and with a popover open.
11. free-friend adoption is tracked in 006, not here.

## Progress (2026-11-13)

Library, done. 34 tests pass on `net10.0` (`NavigationMenuSizingTests`, `TabSwipeGestureTests`, `NavigationLinkTests`, `MenuPlacementCalculatorTests`). The Android target is not built here; the user builds.

- [x] `NavigationLink` is in `Controls` (namespace `CodeSoupCafe.Maui.Controls`), an `ObservableObject`: `Title`, `Icon`, `IconSource` (string), `IconStyle`, `Command`, `CommandParameter`, `AutomationId`, `IsSelected`, `WithParameter`, `Run`. Dropped from the old model: `IconLink`, `IconScale`, `IconTitleStyle`, `Layout`, `ShowMore`, `ForceTitle`. The container decides layout and size now, not the link.
- [x] `LinkIconStyle` moved to `Controls` with explicit values. `LinkTitleStyle` is gone; the title styles are theme keys.
- [x] `NavigationMenuItem` (code-only `Border`): glyph `Label` styled by the app key named by `IconStyle`, or `SvgIcon`; title `Label` with `CscMenuItemTitleStyle` or `CscMenuItemCaptionStyle` (Compact). `IsSelected` follows `Link.IsSelected` and swaps `CscMenuItemStyle` for `CscMenuItemSelectedStyle`. `Press()` runs the tap, so the popover backdrop can press another item in one tap.
- [x] `NavigationMenuList`: `FlexLayout` in a `ScrollView`; `SizeMode` Auto measures `Width` in `OnSizeAllocated`; `SelectionMode` Single marks links, None leaves `IsSelected` to the app; `ShowTitles`; `ViewFor(link)` gives the popover anchor.
- [x] `NavigationMenuStrip`: chevrons and page scroll from free-friend `TabStrip`; `SelectNext`, `SelectPrevious` for the swipe host.
- [x] `TabSwipeHost`, `TabSwipeGesture`, `Platforms/Android/TabSwipeHostHandler`; `UseCodeSoupCafeMaui()` in `Hosting` registers the handler.
- [x] `NavigationMenu`: `Header`, `MenuContent`, `IsCollapsed`, `ExpandCommand`. No unit test: it is view wiring only.
- [x] `ActionMenuOverlay` hosts a `NavigationMenuList` (`Row`, `SelectionMode None`, `ItemSpacing 0`). `ActionMenuItem` deleted; its event args are in `ActionMenuOverlayEventArgs.cs`. `ItemGalleryView.ItemContextCommands` is `IReadOnlyList<NavigationLink>` and uses `WithParameter`.
- [x] Old `NavigationIcon`, `NavigationIconView`, `NavigationIconViewCell`, `NavigationLink`, `LinkIconStyle`, `LinkTitleStyle` moved to `archive/CodeSoupCafe.Maui/UI/NavigationIcon/`.
- [x] Version 3.0.4. README updated.
- [x] User: pack 3.0.4 to `LocalNuGetPackages`, then build BurnCalc.

BurnCalc, code done, not built here.

- [x] `ChartViewToolbar`: one `NavigationMenuList` (`Compact`, `SelectionMode None`) over `ToolLinks`. The links carry `IsSelected`, the burn degree title and its `Burn1..4ColorIcon` style, and `DisabledIcon` for the zoom reset at identity. `ShowTitles` follows `ShowIconLabels`. The group divider line is gone.
- [x] `ChartView.xaml.cs`: the five More rows are `NavigationLink`.
- [x] `NavigationView`: header grid plus `NavigationMenuList` (`Auto`, `SelectionMode None`) over `ObservableCollection<NavigationLink>`. `DynamicTemplateData`, the `ListView`, and the `ItemSelected` handler are gone.
- [x] `ChartExportView` and `OpenFeedbackPromo`: the close buttons are `NavigationMenuItem` (Compact) with the link set in code. The promo logo is `SvgIcon` from `Resources/Raw/surfaceburnlogo.svg` (copied; the embedded copy stays for the charts).
- [x] `ToolButton` and its App.xaml style removed. `MauiProgram` calls `UseCodeSoupCafeMaui()`. Both csproj files reference 3.0.4.
- [x] Answered by the user (2026-11-13): the side panel owns the content. "Anything can be an expanding menu if the screen is right."

## Progress, in-place content (2026-11-13, library 3.0.6)

User report on the Z Fold: the unfolded panel showed plain rows, no border, no strip, and every tap pushed a page. Causes: the panel is at most 320 wide and cards started at 360; `CscMenuItemStyle` had a transparent stroke; the panel used `NavigationMenuList`, not `NavigationMenu`.

User decisions: content shows in place in the panel, folded and unfolded. The panel width stays as it is. Every menu item has a border, including the chart bar and the popover rows.

- [x] `NavigationLink.CreateContent` (`Func<View>?`) and `HasContent`. A link with content is a page in a `NavigationMenu`; a link without content only runs its command. `WithParameter` keeps it.
- [x] `NavigationMenu`: a tap on a link with content selects it, collapses to the strip, and shows the new view. A second tap on the selected link expands. A swipe goes to the neighbor link with content (`NeighborWithContent`, static, tested). `IsCollapsed` is read only; `MenuContent` is gone. `CardMinWidth` and `CompactMaxWidth` pass to the list.
- [x] `NavigationMenuStrip.SelectionMode`: None lets the owner select.
- [x] Theme: `CscMenuItemStroke*` on every item, `CscMenuItemSelectedStroke*` on the selected one. The popover rows use `ItemSpacing 4`, so the borders do not touch.
- [x] Tests: `NavigationMenuNeighborTests` (5). 25 menu and link tests pass.
- [x] BurnCalc: `NavigationView` is a `NavigationMenu` with the banner as `Header`, `CardMinWidth` 280. Content links: Quick Calculate, Preferences, In-App Purchases, Privacy Policy, EULA (iOS), About. Command links: Charts, Feedback, Privacy options, Store listing.
- [x] BurnCalc: `QuickCalculateView` and `PreferencesView` are now `ContentView` (`Loaded` and `Unloaded` replace `OnAppearing` and `OnDisappearing`). Quick Calculate's Clear toolbar item is a Clear button in the view. `WebContentView` and `InAppPurchasesView` are new; `WebViewPage` and `InAppPurchasesPageView` host them for the pushes from other screens. `InAppPurchasesView.CloseRequested` replaces its `PopAsync` calls: the page pops, the panel goes back to the cards.
- [x] BurnCalc: `NavigationAdapter.Push` closes the side panel first, so a page opened from panel content does not land behind the panel.
- [x] User: pack 3.0.6, build, and check on the Fold.

### Slice: move animation, back arrow, panel stays open (3.0.10, 2026-11-13)

User request: the change from cards to the strip moves each item into its new size and place. No Charts link; an arrow goes back to the cards. A link that leaves the app does not close the panel. Only the user closes it, or a close button at the top right of the large view.

- [x] `NavigationMenu`: on a change between cards and strip, copies of the items fly from the old bounds to the new ones (`MoveFrom`, static, tested), then the real items show. The arriving content or header fades in. A tap during a move ends it first. `AnimateTransitions` (default true) turns it off; `TransitionLength` is 250 ms.
- [x] `NavigationMenu.BackLink`: the look of a fixed arrow left of the strip. A tap shows the cards again.
- [x] `NavigationMenuStrip.ViewFor` and `ScrollToAsync`. A hidden strip does not start its own scroll. `NavigationMenuList.ViewFor` returns `NavigationMenuItem`.
- [x] Tests: `NavigationMenuMoveTests` (4). 33 menu tests pass.
- [x] BurnCalc: Charts link removed. Feedback, Store listing, and Privacy options no longer close the panel. A Feedback page push still closes it, so the page is not behind the panel. The banner has a close item (`IconClose`, `InvertedIcon`) at the top right. `AnimateTransitions` follows `EnableAnimations`.
- [x] User: build 3.0.10 and check on the Fold.

### Slice: loading indicator, kept content, idle prebuild (3.0.24, 2026-11-15)

User report: a page change in the panel has a delay with no indicator (BurnCalc). free-friend shows an indicator, but no swipe works during the build. Cause: MAUI builds a view only on the main thread. The menu built the content inside the tap, and BurnCalc built a new view on each visit.

- [x] `NavigationMenu`: a content not built yet shows an `ActivityIndicator`. The build runs after the next drawn frame and after a move ends (`MainThreadPacing.AfterNextFrame`).
- [x] `NavigationContentCache` (tested): a link is built one time and shown again as it was. `NavigationLink.KeepsContent` (default true); false builds a new view on each visit. A new `CreateContent` drops the kept view.
- [x] `NavigationMenu.PrebuildsContent`: while true, the kept contents not built yet are built one per idle moment of the main thread (`MainThreadPacing.WhenIdle`, Android looper idle handler). The app sets it true while the panel is open.
- [x] Tests: `NavigationContentCacheTests` (6). 88 filtered menu tests pass.
- [x] BurnCalc: the web links (Feedback, Privacy Policy, EULA, About) set `KeepsContent = false` (user decision). `HomeView` sets `PrebuildsContent` from `IsPresented`.
- [x] free-friend: `NavigationPanelView` builds the tab view directly in `CreateContent` (no `TabContentHost` in the panel) and sets `PrebuildsContent` from `IsOpen`.
- [x] Review fixes (3.0.24): the prebuild also starts on a handler change, a `ShowsContentInPlace` change, and a strip-to-strip change. iOS and Mac Catalyst wait for a `CADisplayLink` frame, not a plain dispatch. BurnCalc: the In-App Purchases "not connected" label clears after a load that works; Preferences sets its radio on each show without the change handler.
- Known limit: a prebuild step is one main-thread block. A touch that starts in that moment waits for it. No build timings are measured yet. The iOS path is compiled but not run.
- [x] User: build 3.0.24 and check both apps on a device.

## Out of scope

- free-friend code changes. 006 owns them.
- Any change to `ReflectionTextView`.
- Shell or `FlyoutPage` structure changes. The panel width stays as it is.

## Done when

- One `NavigationLink`, one `NavigationMenuItem`, one `SvgIcon` draw the chart bar, the flyout, the popover rows, and the strip.
- `ActionMenuItem`, `ToolButton`, `NavigationIconView`, `NavigationIconViewCell`, and the overlay's own row template no longer exist.
- The user confirms the three sizes, the popover, and the collapse on the device.
- 2026-11-24: Device checks done (user). Open, pre-existing: in the showcase, the large (Card size) navigation cards have their bottom border cut off. free-friend shows its cards correctly, so it may not matter in real use. Not fixed.
