---
status: in-progress
created: 2026-11-12
priority: medium
tags:
- migration
- cleanup
depends_on:
- 003-action-menu-overlay
- 004-svg-icon-and-snapshot-canvas
- 005-scroll-settle-gate
parent: 001-shared-ui-extraction
created_at: 2026-11-12T21:48:24.477707100Z
updated_at: 2026-11-13T03:23:48.175360100Z
transitions:
- status: planned
  at: 2026-11-12T21:48:30.506851200Z
- status: in-progress
  at: 2026-11-13T03:23:48.175360100Z
---
# Adopt CodeSoupCafe.Maui in host apps, remove unused CodeSoupCafe code

## Host app A - unused CodeSoupCafe code (found 2026-11-12, check with grep before removal)

- `CodeSoupCafe.MoreMenu/` project: not in the host app A solution and no project references it. Done 2026-11-12: moved to `archive/CodeSoupCafe.MoreMenu/` (files still staged, not committed).
- Changed 2026-11-12 (user request): `CodeSoupCafe.Infrastructure` and `CodeSoupCafe.Xamarin.Drawing` moved into this library. See "Infrastructure and Drawing move" below.
- `CodeSoupCafe.Infrastructure` files (now in this library) that host app A does not use: `Drawing/BitmapInfo`, `Drawing/Mandelbrot`, `HttpExtensions`, `ObjectExtensions`, `BillingProductDiscount*`, `ClientLeadDetails`, `InterfaceOnlyContractResolver`, `IRegistrarModule`, `EntryBehaviorAdapter`, `IsValidEmailBehavior`, `ItemTappedBehavior`, `EmptyPaddingViewCell`, `CharAddValueConverter`, `UpperCaseConverter`, `SliderView(Cell)`, `ISliderValue`. Files excluded with `Compile Remove` (`Threading/`, `Validators/`, `Registration/*`) are on disk too.

## Infrastructure and Drawing move (2026-11-12, uncommitted)

User decisions: port to SkiaSharp 3 now, host app A uses the local NuGet package, AppCenter calls become logger calls, Fody is dropped.

- [x] `CodeSoupCafe.Infrastructure/*` to `Infrastructure/`, namespace `CodeSoupCafe.Xamarin.*` to `CodeSoupCafe.Maui.Infrastructure.*`.
- [x] `CodeSoupCafe.Xamarin.Drawing/*` and `Infrastructure/Drawing/{BitmapInfo,Mandelbrot}` to `Drawing/`, namespace `CodeSoupCafe.Maui.Drawing.*`.
- [x] More menu to `UI/MoreMenu/` (best match by content): `MoreMenuNavigation`, `MoreMenuDataTemplates`, `NavigationIconViewCell`, `SliderView`, `SliderViewCell`, `ISliderValue`, `SetMoreMenuVisibility`. `NavigationIcon`, `NavigationLink`, and `DynamicTemplateData` stay in `Infrastructure/Views/Navigation` and `Views/Selectors`, because non-menu code uses them too.
- [x] `Crashes.TrackError` to `LogHost.Default.Error` (the Splat logger). `Logger` writes to Debug only.
- [x] SkiaSharp 3: `SKMatrix.Make*` and the static `PostConcat(ref ...)` in `TouchManipulationManager`. `NavigationIcon` draws through `SvgPictureCache` (Svg.Skia).
- [x] Library csproj: added AsyncAwaitBestPractices.MVVM 6.0.4, Microsoft.Extensions.Caching.Memory, Newtonsoft.Json, Plugin.InAppBilling, TimeZoneConverter, `NoWarn CS0618`, the old `Compile Remove` list.
- [x] Host app A: `PackageReference CodeSoupCafe.Maui 3.0.0`, a `nuget.config` with the `..\LocalNuGetPackages` folder feed, SkiaSharp 3.116.1, Splat 21.0.0, System.Reactive 6.0.1, no SkiaSharp.Svg or SkiaSharp.Extended, `UseMauiCommunityToolkit()`, 89 files changed to the new namespaces, both old projects removed from its solution, the signing pfx kept in `archive/`.
- [ ] Deferred (user, 2026-11-12: skip the device steps and NuGet for now): pack 3.0.0 into `LocalNuGetPackages`, build host app A, check the pan and zoom, the navigation icons, and the menu on the device.
- [x] Duplicates merged (2026-11-13). The kept copy is the one host app A already uses. The other copy moved to `archive/CodeSoupCafe.Maui/`.
  - `GlobalBroadcaster`: kept `Infrastructure.Messaging` (the MessagingCenter bus, `Broadcast(type, sender, delay)`, `Action<T>` callbacks). It now uses `MainThread`, not `Device`. Not WeakReferenceMessenger: a host app view subscribes without disposing, and WeakReferenceMessenger throws on a second register. `ItemGalleryViewModel` moved to it. Nothing subscribes to its `ImageLoadingState`.
  - `Debounce`: kept `Infrastructure.Extensions.ReactiveExtensions`.
  - `DataTemplateTyped`: kept `Infrastructure` (the `infrastructure:` XAML prefix that host app A uses). `Helpers/` is now empty.
  - `NotifyPropertyChanged`: the `Infrastructure.Views` copy was already gone in 3.0.3 (same members). Host app A code that used it now imports `CodeSoupCafe.Maui.Infrastructure`. Without this, host app A does not build against 3.0.3 or later.

## Host app A - adoption

- [x] SkiaSharp 2.88.9 to 3.116.1 (done in the move above).
- [x] An edit page uses the shared popover menu (2026-11-12). User correction: every button that opens a choice opens `ActionMenuOverlay`. Action sheets and the native overflow are not kept. Choice buttons anchor the menu to their toolbar buttons. The "More" toolbar item opens the menu at the top right with the five old overflow items.
- [x] Removed the dead MoreMenu plumbing in host app A: `SetMoreMenuVisibility` broadcasts, the hide timer in the middleware, three delay constants, the `MoreMenu` Frame style, and the CSS rules.
- [x] Library MoreMenu archived (2026-11-12). `NavigationIconViewCell` moved to `Infrastructure/Views/Navigation` (namespace `CodeSoupCafe.Maui.Infrastructure.Views.Navigation`), next to `NavigationIcon`. The rest of `UI/MoreMenu` moved to `archive/CodeSoupCafe.Maui/UI/MoreMenu/`. The host app A navigation view uses the new namespace. Nothing else used the archived types. The library README is updated.
- [x] Shared icons ship in the library (user request 2026-11-12): `Resources/Icons/*.svg` are embedded resources, `CscIcons` has the constants (`csc-icon:` scheme), and `SvgIcon` reads them from the DLL. A NuGet package does not carry `MauiAsset` files, so embedding is the only way the icons reach a host app. Tests: `CscIconsTests`.
- [x] Fit math (2026-11-12): `FitMatrix.MaxScaleCentered` uses the smaller of the width and height ratios. The old rule scaled by the longer side of the drawing, so the drawing overflowed narrow screens (the Z Fold 3 cover screen cut off both sides). `LibraryExtensions.CreateMaxScaleCenteredMatrix` now calls it. Tests: `FitMatrixTests`.
- [x] `ActionMenuOverlay` scrolls: the rows sit in a `ScrollView`, and `MenuSize` caps the menu at the root height, so a long list fits on the Z Fold 3 cover screen.
- [ ] User: build host app A on 3.0.1, and check the menus, the zoom, the fit on the Z Fold 3, the flyout icons, and the grid scroll. The library is 3.0.1 (packed 2026-11-12). Both host app A projects reference 3.0.1. A new version number avoids the stale NuGet cache. Bump the version again for the next library change.
  - Restore: `dotnet restore <host-app-solution>.sln --force`
- [x] The host app A canvas tile uses `SnapshotCanvasView` (2026-11-12). It is now a plain class (no XAML). `DrawContent` clears with the background color, so the shared PNG keeps its white background. The state subscription lives while the view has a handler.
  - Library: `SnapshotCanvasView.EncodeSnapshot()` gives the snapshot as PNG. The host app share action encodes both sides before any dialog, because a snapshot is freed when the view loses its handler.
  - Library (from review): `DrawContent` returns `bool`. False (data not ready, or an error) keeps no snapshot, so the next paint draws again, as the old `isLoaded` flag did. The canvas tile also redraws on a `BackgroundColor` change and subscribes only while it has a handler. Tests: `SnapshotCanvasViewTests` (9 pass).
  - Host app A needs the re-packed 3.0.0 for `EncodeSnapshot` and the `bool` `DrawContent` (CS1061 on the old cached package).
  - The grid `CollectionView` has `ScrollSettleBehavior`. A `ListView` gets no gate, because the behavior attaches to `ItemsView`. Its scroll handler is removed, and the snapshot redraws itself.
  - Removed: every `ImageLoadingState.ForceRedraw` broadcast (grid scroll, list scroll, ad size change, orientation change), the two `Debounce` scroll handlers, and four unused delay constants. A size change draws again because the snapshot no longer fits.
  - `Padding` to `Margin` on the canvases of a side-by-side view (`SKCanvasView` has no `Padding`).
- [ ] Remove the unused files above, one commit per group. The UI part of `CodeSoupCafe.Xamarin.Drawing` (touch manipulation) moves to the library only if host app B needs it. Otherwise it stays.
- [x] AppCenter `Crashes.TrackError` in the moved code becomes a logger call (done in the move above).

## Host app B - adoption

- [ ] Replace `ActionMenuOverlay`, `SvgButton` and its hand-written SVG renderer, `ScrollSettleDetector`, and `ObservableRangeCollection` with the library versions. Keep the app's resource keys as overrides of the library theme keys.
  - [x] `ScrollSettleDetector` (2026-11-25): the app's own detector and its tests are deleted. `ScrollSettleBehavior` sits on five lists (`LoadNewer*`/`LoadMore*` commands, `EdgeThreshold` 5); two of them lose `RemainingItemsThreshold`. A row view asks the gate for its waveform (`RequestLoad`) when bound, parented and realized, and again at every settle. A detail page has no gate, so its view loads at once. Gone from the app: the page sweep, the visible-count estimate, the off-screen cancel, the edge paging, the waveform load command chain, and the loader's cancel API with its four tests (a started decode runs to its end and is stored; the gate drops rows before they start). The view model keeps `IsScrolling` for the held new rows, driven by the gate's phases. `LoadNewer*` commands refuse while a search is shown (the rule moved from the page into `CanExecute`). The loader tests (7) pass; the app builds for Windows.
- [ ] Run the existing tests that cover these classes, moved or still in the app.

## Done when

- No host app has its own copy of a part that the library provides.
- The user checks both host apps on the device: the menus, a rotation with a menu open, a fast scroll, and a grid of canvas tiles.
