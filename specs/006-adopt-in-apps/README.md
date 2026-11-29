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
# Adopt CodeSoupCafe.Maui in SurfaceBurnCalc and free-friend, remove unused CodeSoupCafe code

## SurfaceBurnCalc - unused today (found 2026-11-12, check with grep before removal)

- `CodeSoupCafe.MoreMenu/` project: not in `tbsa-burn-calc.sln` and no project references it. Done 2026-11-12: moved to `archive/CodeSoupCafe.MoreMenu/` (files still staged, not committed).
- Changed 2026-11-12 (user request): `CodeSoupCafe.Infrastructure` and `CodeSoupCafe.Xamarin.Drawing` moved into this library. See "Infrastructure and Drawing move" below.
- App files that `BurnCalc.csproj` excludes with `Compile Remove` but that are still on disk, for example `ScrollBoundListView.cs`, `FastScrollListView.cs`, `SplashPageView/Brot`, `ScrollViewCoordinates.cs`, and the old gateways.
- `CodeSoupCafe.Infrastructure` files that the app does not use: `Drawing/BitmapInfo`, `Drawing/Mandelbrot`, `HttpExtensions`, `ObjectExtensions`, `BillingProductDiscount*`, `ClientLeadDetails`, `InterfaceOnlyContractResolver`, `IRegistrarModule`, `EntryBehaviorAdapter`, `IsValidEmailBehavior`, `ItemTappedBehavior`, `EmptyPaddingViewCell`, `CharAddValueConverter`, `UpperCaseConverter`, `SliderView(Cell)`, `ISliderValue`. Files excluded with `Compile Remove` (`Threading/`, `Validators/`, `Registration/*`) are on disk too.

## Infrastructure and Drawing move (2026-11-12, uncommitted)

User decisions: port to SkiaSharp 3 now, BurnCalc uses the local NuGet package, AppCenter calls become logger calls, Fody is dropped.

- [x] `CodeSoupCafe.Infrastructure/*` to `Infrastructure/`, namespace `CodeSoupCafe.Xamarin.*` to `CodeSoupCafe.Maui.Infrastructure.*`.
- [x] `CodeSoupCafe.Xamarin.Drawing/*` and `Infrastructure/Drawing/{BitmapInfo,Mandelbrot}` to `Drawing/`, namespace `CodeSoupCafe.Maui.Drawing.*`.
- [x] More menu to `UI/MoreMenu/` (best match by content): `MoreMenuNavigation`, `MoreMenuDataTemplates`, `NavigationIconViewCell`, `SliderView`, `SliderViewCell`, `ISliderValue`, `SetMoreMenuVisibility`. `NavigationIcon`, `NavigationLink`, and `DynamicTemplateData` stay in `Infrastructure/Views/Navigation` and `Views/Selectors`, because non-menu code uses them too.
- [x] `Crashes.TrackError` to `LogHost.Default.Error` (the app's Splat logger). `Logger` writes to Debug only.
- [x] SkiaSharp 3: `SKMatrix.Make*` and the static `PostConcat(ref ...)` in `TouchManipulationManager`. `NavigationIcon` draws through `SvgPictureCache` (Svg.Skia).
- [x] Library csproj: added AsyncAwaitBestPractices.MVVM 6.0.4, Microsoft.Extensions.Caching.Memory, Newtonsoft.Json, Plugin.InAppBilling, TimeZoneConverter, `NoWarn CS0618`, the old `Compile Remove` list.
- [x] BurnCalc: `PackageReference CodeSoupCafe.Maui 3.0.0`, `nuget.config` with `..\LocalNuGetPackages`, SkiaSharp 3.116.1, Splat 21.0.0, System.Reactive 6.0.1, no SkiaSharp.Svg or SkiaSharp.Extended, `UseMauiCommunityToolkit()`, 89 files changed to the new namespaces, both projects removed from the sln, the signing pfx kept in `archive/`.
- [ ] Deferred (user, 2026-11-12: skip the device steps and NuGet for now): pack 3.0.0 into `LocalNuGetPackages`, build BurnCalc, check the chart pan and zoom, the navigation icons, and the menu on the device.
- [x] Duplicates merged (2026-11-13). The kept copy is the one BurnCalc already uses. The other copy moved to `archive/CodeSoupCafe.Maui/`.
  - `GlobalBroadcaster`: kept `Infrastructure.Messaging` (the MessagingCenter bus, `Broadcast(type, sender, delay)`, `Action<T>` callbacks). It now uses `MainThread`, not `Device`. Not WeakReferenceMessenger: `TouchManipulationView` subscribes without disposing, and WeakReferenceMessenger throws on a second register. `ItemGalleryViewModel` moved to it. Nothing subscribes to its `ImageLoadingState`.
  - `Debounce`: kept `Infrastructure.Extensions.ReactiveExtensions`.
  - `DataTemplateTyped`: kept `Infrastructure` (the BurnCalc XAML `infrastructure:` prefix). `Helpers/` is now empty.
  - `NotifyPropertyChanged`: the `Infrastructure.Views` copy was already gone in 3.0.3 (same members). Five BurnCalc view models and the `UserLoginView` alias now import `CodeSoupCafe.Maui.Infrastructure`. Without this, BurnCalc does not build against 3.0.3 or later.

## SurfaceBurnCalc - adoption

- [x] SkiaSharp 2.88.9 to 3.116.1 (done in the move above).
- [x] Chart edit page uses the shared popover menu (2026-11-12). User correction: every button that opens a choice opens `ActionMenuOverlay`. Action sheets and the native overflow are not kept. Burn degree and Zone type anchor to their toolbar buttons. The "More" toolbar item opens the menu at the top right with the five old overflow items. The zone list now comes from the region paths of the visible side. Before, it came from `CalculationSummary`, which is empty until something is drawn, so the button did nothing.
- [x] Removed the dead MoreMenu plumbing in BurnCalc: `SetMoreMenuVisibility` broadcasts, the hide timer in the middleware (now `ActionConsoleMiddleware`), three delay constants, the `MoreMenu` Frame style, and the CSS rules.
- [x] Library MoreMenu archived (2026-11-12). `NavigationIconViewCell` moved to `Infrastructure/Views/Navigation` (namespace `CodeSoupCafe.Maui.Infrastructure.Views.Navigation`), next to `NavigationIcon`. The rest of `UI/MoreMenu` moved to `archive/CodeSoupCafe.Maui/UI/MoreMenu/`. BurnCalc `NavigationView` uses the new namespace. Nothing else used the archived types. The library README is updated.
- [x] Shared icons ship in the library (user request 2026-11-12): `Resources/Icons/*.svg` are embedded resources, `CscIcons` has the constants (`csc-icon:` scheme), and `SvgIcon` reads them from the DLL. A NuGet package does not carry `MauiAsset` files, so embedding is the only way the icons reach the app. Tests: `CscIconsTests`.
- [x] Fit math (2026-11-12): `FitMatrix.MaxScaleCentered` uses the smaller of the width and height ratios. The old rule scaled by the longer side of the chart, so the body overflowed narrow screens (Z Fold 3 cover screen cut off both hands). `LibraryExtensions.CreateMaxScaleCenteredMatrix` now calls it. Tests: `FitMatrixTests`.
- [x] TBSA calculation (user decision 2026-11-12: "proper accurate scaling, not wrong values"): `CalculateChartByArea` keeps the new fit. The old rule clipped regions between half as wide and as wide as they are tall off the 25 x 50 grid, so burns at their edges were not counted. Zone percentages on existing charts can change when they are recalculated. Test: `RegionOfAnyShape_StaysInsideTheCalculationGrid` passes (2026-11-12, with the rest of `FitMatrixTests`).
- [x] `ActionMenuOverlay` scrolls: the rows sit in a `ScrollView`, and `MenuSize` caps the menu at the root height, so the full zone list fits on the Z Fold 3 cover screen.
- [ ] User: build BurnCalc on 3.0.1, and check the menus, the zone zoom, the fit on the Z Fold 3, the flyout icons, and the chart grid scroll. The library is 3.0.1 (packed 2026-11-12). `BurnCalc.csproj` and `BurnCalc.State.csproj` both reference 3.0.1. A new version number avoids the stale NuGet cache. Bump the version again for the next library change.
    dotnet restore C:\Projects\SurfaceBurnCalc\tbsa-burn-calc.sln --force
- [x] `RenderCanvas` uses `SnapshotCanvasView` (2026-11-12). It is now a plain class (`RenderCanvas.cs`, no XAML). `DrawContent` clears with the background color, so the shared PNG keeps its white background. The chart state subscription lives while the view has a handler. `RenderChart` now extends `SKCanvas`.
  - Library: `SnapshotCanvasView.EncodeSnapshot()` gives the snapshot as PNG. `ChartSummaryView` share encodes both sides before any dialog, because a snapshot is freed when the view loses its handler.
  - Library (from review): `DrawContent` returns `bool`. False (data not ready, or an error) keeps no snapshot, so the next paint draws again, as the old `isLoaded` flag did. `RenderCanvas` also redraws on a `BackgroundColor` change and subscribes only while it has a handler. Tests: `SnapshotCanvasViewTests` (9 pass).
  - BurnCalc needs the re-packed 3.0.0 for `EncodeSnapshot` and the `bool` `DrawContent` (CS1061 on the old cached package).
  - Open, outside this spec: `BurnCalc.Tests/CalculateChartByAreaTests.cs:38` uses `Constants.CurrentChartVersion`, which moved to `StateConstants`.
  - The chart grid `CollectionView` has `ScrollSettleBehavior`. The zone list in `ChartZoneView` is a `ListView`, so it gets no gate; its scroll handler is removed, and the snapshot redraws itself.
  - Removed: every `ImageLoadingState.ForceRedraw` broadcast (grid scroll, zone scroll, ad size change, summary orientation), the two `Debounce` scroll handlers, and four unused delay constants. A size change draws again because the snapshot no longer fits.
  - `ChartSideBySideView`: `Padding` to `Margin` on the canvases (`SKCanvasView` has no `Padding`).
- [ ] Remove the unused files above, one commit per group. The UI part of `CodeSoupCafe.Xamarin.Drawing` (touch manipulation) moves to the library only if free-friend needs it. Otherwise it stays.
- [x] AppCenter `Crashes.TrackError` in the moved code becomes a logger call (done in the move above).

## free-friend - adoption

- [ ] Replace `ActionMenuOverlay`, `SvgButton`/`SvgRenderer`, `ScrollSettleDetector`, and `ObservableRangeCollection` with the library versions. Keep the app's resource keys as overrides of the library theme keys.
  - [x] `ScrollSettleDetector` (2026-11-25): `app/Pages/ScrollSettleDetector.cs` and its tests are deleted. `ScrollSettleBehavior` sits on both Conversations lists (`LoadNewer*`/`LoadMore*` commands, `EdgeThreshold` 5), the agent gallery, the model picker and the transcript lines; the last two lose `RemainingItemsThreshold`. `ConversationPlaybackView` asks the gate for its waveform (`RequestLoad`) when bound, parented and realized, and again at every settle; the detail page has no gate, so its view loads at once. Gone from the app: the page sweep, `EstimateInitialVisibleCount`, `CancelLoadsOffScreen`, `LoadPagesAtEdges`, the `LoadWaveformCommand` chain through `ConversationItemView`, `RequestWaveformLoad`, `CancelWaveformLoadsOutside`, and `IWaveformLoader.CancelPendingExcept` with its four tests (a started decode runs to its end and is stored; the gate drops rows before they start). The view model keeps `IsScrolling` for the held new rows, driven by the gate's phases. `LoadNewer*` commands refuse while a search is shown (the rule moved from the page into `CanExecute`). `WaveformLoaderTests` (7) pass; the app builds for Windows.
- [ ] Run the existing tests that cover these classes, moved or still in the app.

## Done when

- Neither app has its own copy of a part that the library provides.
- The user checks both apps on the device: the menus, a rotation with a menu open, a fast scroll, and the chart grid.
