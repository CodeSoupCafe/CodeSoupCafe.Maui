---
status: complete
created: 2026-11-14
priority: medium
tags:
- ui
- navigation
- menu
depends_on:
- 008-navigation-menu-item-and-strip
created_at: 2026-11-14T00:24:58.602674300Z
updated_at: 2026-11-23T02:08:47.528507400Z
completed_at: 2026-11-23T02:08:47.528507400Z
transitions:
- status: complete
  at: 2026-11-23T02:08:47.528507400Z
---
# Navigation menu pins

> **Status**: draft · **Priority**: medium · **Created**: 2026-11-14

## Overview

free-friend puts its Settings tabs and supporting pages in a `NavigationMenu` side panel (free-friend spec 325). The user must be able to pin cards to the top. The pin copies the free-friend Agents output card pin. The pin is faded when off and solid when on, and a tap toggles it. Pinned cards go first. There is no drag and no long press.

## Design

- `NavigationLink` gets `IsPinned` and `PinOrder`. `WithParameter` copies both.
- `NavigationMenuOrder.Arrange` gives the show order: pinned links by `PinOrder`, then the other links in source order. The sort is stable.
- `NavigationMenuList` and `NavigationMenuStrip` build their items in that order. They rebuild when a link's `IsPinned` or `PinOrder` changes. `NavigationMenu.NeighborWithContent` swipes in the same order.
- `NavigationMenuItem` gets `CanPin` and `PinCommand`. The pin is an `SvgButton` with `CscIcons.Pin` and `CscIconButtonStyle`, at the right end of a Row and the top right of a Card. Compact items show no pin. Unpinned opacity is 0.35.
- `NavigationMenu` and `NavigationMenuList` get `CanPin` (default false) and `PinCommand`. The menu passes them to its list only, so the strip never shows a pin.
- The library only reports the pin tap. The app sets `IsPinned` and `PinOrder` and stores them.
- `NavigationLinkOrderWatcher` is shared by the list and the strip. It watches each link once. A pin change asks for one rebuild on the UI thread, so `IsPinned` plus `PinOrder` give one rebuild, and a change from a background thread is safe. A detached list or strip stops watching its links, so a long-lived view model keeps no closed page alive. A view attached again watches the links again.
- The menu's fly-in animation looks up each item view again after its waits, so a pin change mid-move does not fly copies to a detached view. The copies get `CanPin`.
- An item ignores a tap that lands inside its pin (`NavigationMenuItem.IsInside`), in case a platform sends the pin tap to the item too.

### Banner text slide

The side panel header is a `ReflectionTextView`, the same as SurfaceBurnCalc. During `PlayIntro` the text slides gently from left to right while it fades in.

- `ReflectionIntroTimeline.TextSlide(progress)` gives the part of the slide distance the text still has to travel. It eases out (cubic) and ends at progress 0.7, before the reflection finishes.
- `ReflectionBannerStyle` gets `TextSlide` (pixels, default 0). The renderer moves the text x by it, so the text glow and the text reflection move with the text. The mascot stays still.
- `ReflectionTextView` gets `TextSlideDistance` (device-independent units, default 24) and `IntroLength` (milliseconds, default 1600). The view converts units to pixels from the canvas width.
- Both apps get the slide when they move to 3.0.11 or later, because the default is not 0.

### Smooth move, narrow screens, and drawer drags (3.0.13)

The free-friend device check found three problems. A tap flashed, because the header and the list hid in one frame and the content was built at once. A sideways drag on the strip closed the Shell flyout. A phone has no room for a Settings tab in the panel.

- The menu has two layers in one cell: `expandedLayer` (header and list) and `collapsedLayer` (strip bar and content). A change of layer never changes a row height.
- To the strip: the header slides up by its own height (`HeaderShiftFor`) and fades, while the item copies fly into the strip. The content is built after the copies land, then rises 16 units into place as it fades in. To the list: the header slides back down and fades in, and the content fades out.
- `ShowsContentInPlace` (default true). False keeps the list on a tap on a link with content and raises `ContentRequested` with the link. A change to false shows the list again.
- `BackCommand`. When set, the back arrow runs it, and a second tap on the selected item does nothing (`ActionForTap` with `canExpand: false`). A page that shows one link's content uses it to leave the page.
- `ActionForTap` gives the tap result as a `NavigationMenuTapAction`: `None`, `Select`, `Expand`, or `RequestContent`.
- `TabSwipeHost.ClaimsDrawerDrags` (default false). On Android, a touch down on the host asks the open drawer that holds it to leave the touch alone (`RequestDisallowInterceptTouchEvent`). The menu sets it on `collapsedLayer`, which holds the strip, so the strip scrolls and the content swipes. A host in a drawer's main content claims nothing. `IsDrawerOpen` throws for the main content, so the side gravity is checked first.

## Plan

- [x] `IsPinned`, `PinOrder`, `WithParameter` copy
- [x] `NavigationMenuOrder.Arrange` and `ChangesOrder`
- [x] List and strip order, rebuild on a pin change, neighbor order
- [x] Pin button on Row and Card, `CanPin`, `PinCommand`
- [x] `pin_icon.svg` and `CscIcons.Pin`
- [x] README section
- [x] Banner text slide: `TextSlide` timeline, renderer offset, `TextSlideDistance`, `IntroLength`
- [x] Version 3.0.11
- [x] 3.0.13: two layers, header slides with the list, content after the move, `ShowsContentInPlace`, `ContentRequested`, `BackCommand`, `ActionForTap`, `ClaimsDrawerDrags`
- [ ] Pack 3.0.13 to `c:\Projects\LocalNuGetPackages` (the user runs it)
- [x] 3.0.21 (2026-11-15): cards fill each row in whole units with 1 unit free, so pixel rounding never wraps the last card (it made one card per row and a scroll). From four per row, as many cards as fit at 180, so a wide row has no gap at its end. `NavigationMenu.ListPadding` / `NavigationMenuList.ContentPadding` keep the cards off the edge; the cards size to the width inside it. SurfaceBurnCalc sets 8. 41 filtered sizing tests pass.
- [ ] Pack 3.0.21 (the user runs it). Both apps reference it.

## Test

- [x] `NavigationMenuOrderTests`: source order, pinned order, stable ties, unpinned links ignore `PinOrder`, null, `ChangesOrder`, swipe order, `WithParameter`, `ShowsPin`.
- [x] `NavigationLinkOrderWatcherTests`: immediate rebuild with no dispatcher, one queued rebuild for two pin changes, other changes ignored, unwatch, a duplicate link watched once, re-watch drops old links, and the pin tap bounds check.
- [x] `ReflectionIntroTimelineTests`: the slide starts full, rests at 0, only moves right, slows down, and ends before the reveal.
- [x] `NavigationMenuTapTests`: select, expand, no expand with a back command, request content when not in place, a link without content, header shift.
- [ ] Device: a tap on the pin does not also open the card (nested tap gestures on Android).
- [ ] Device: the banner text slides in gently while it fades in, in free-friend and SurfaceBurnCalc.
- [ ] Device: a card tap moves the header up with the list, with no flash, and the content fades in under the strip.
- [ ] Device: in an open Shell flyout, a sideways drag on the strip scrolls it and the flyout stays open.
- [ ] Device: the cards keep a margin from the panel edge, fill each row, and do not scroll when they fit on the screen.

## Notes

The pin is a child `SvgButton` inside the item `Border`, and each has its own tap gesture. On Android the child gesture is expected to take the touch. The item also ignores taps inside the pin bounds. This is not checked on a device yet.

A rebuild clears the list layout. A pin tap far down a long list may reset the scroll position. Check this on a device.

Not changed: the pin view is created for every item, even with `CanPin` false. It is never added to the layout then, so the layout does not change for SurfaceBurnCalc.

The Android drawer claim compiles only for the Android target. The filtered tests do not build the Android target, so the pack is the first Android compile.

The local feed has a stale `CodeSoupCafe.Maui.3.1.0.nupkg` (MIT, from the first commit). An exact version reference resolves correctly. A floating `3.*` reference would pick 3.1.0.
