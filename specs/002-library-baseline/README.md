---
status: in-progress
created: 2026-11-12
priority: high
tags:
- build
- packages
- theme
parent: 001-shared-ui-extraction
created_at: 2026-11-12T21:48:23.109523700Z
updated_at: 2026-11-12T22:12:54.511634100Z
transitions:
- status: planned
  at: 2026-11-12T21:48:29.273087900Z
- status: in-progress
  at: 2026-11-12T22:12:54.511634100Z
---
# Library baseline - packages, build, theme keys, range collection

## Problem

CodeSoupCafe.Maui cannot host the shared parts in its current state.

- Its package versions differ from free-friend: ReactiveUI 19.5.31 (free-friend uses 26.0.1), and no SkiaSharp (free-friend uses 3.116.1).
- `CodeSoupCafe.Maui.csproj` includes `CodeSoupCafe.MoreMenu\**\*.cs` twice. The SDK default glob already includes those files, so expect NETSDK1022 (duplicate Compile items).
- `RangedObservableCollection.AddRange` sends `Reset`. A bound CollectionView then rebinds every row.

## Plan

- [x] Packages: ReactiveUI 26.0.1, ReactiveUI.Maui 26.0.1, ReactiveUI.SourceGenerators 4.2.0, SkiaSharp 3.116.1, SkiaSharp.Views.Maui.Controls 3.116.1. Use the same versions as free-friend. Check each with context7 before the change.
- [x] Remove the duplicate `Compile`/`MauiXaml` includes. Spec 003 replaces the MoreMenu folder. Ask the user before removing the folder.
- [x] Theme: add a library `ResourceDictionary` with keyed colors and styles for the menu and the icons (surface, stroke, shadow, icon tint, light and dark values from free-friend). Consumers override the keys. Controls use `DynamicResource`.
- [x] Range collection: replace `RangedObservableCollection` with free-friend's keyed `ObservableRangeCollection`, including the batched-notice fix from free-friend spec 324 Phase 3. Move its tests.
- [x] Packaging: keep `upload-to-nuget.ps1` as the release path. Apps reference the package. During development use a local folder feed.

## Done when

- The library builds for all target frameworks with no NETSDK1022.
- The range collection tests pass in this repo.

## Progress (2026-11-12)

The user chose to build the shared modules in this library only. free-friend and SurfaceBurnCalc do not change yet (spec 006 waits).

- Packages: no context7 tool was available. The versions come from the local NuGet cache and nuget.org nuspec files.
  - ReactiveUI.Maui 26.0.1 needs Microsoft.Maui.Controls 10.0.110 or later, so Controls moved from 10.0.11 to 10.0.110 (the free-friend `MauiVersion`).
  - ReactiveUI 26 does not depend on System.Reactive. The library keeps System.Reactive 6.0.1 for `ReactiveExtensions` and the new scroll gate.
  - Svg.Skia 4.8.0 is added for spec 004.
- MoreMenu: the user chose "archive it now". The folder moved to `archive/CodeSoupCafe.MoreMenu/`. Nothing was deleted. Its project left the solution. `DefaultItemExcludes` keeps `archive/` and `tests/` out of the library build.
- Theme: `Resources/Styles/CodeSoupCafeTheme.xaml`. Color and brush keys per theme (`Csc...Light`, `Csc...Dark`), and four styles: `CscActionMenuStyle`, `CscActionMenuLabelStyle`, `CscIconButtonStyle`, `CscIconStyle`. Apps merge the dictionary and override a key in their own resources. The styles use the color keys as static resources, so to change only a color, an app overrides the style that uses it.
- Range collection: `Collections/ObservableRangeCollection.cs` plus `Collections/KeyEqualityComparer.cs`. `AddRange` sends one Add with all items and the start index. `RemoveRange` and `ReplaceRange` send one notice per contiguous run. `RangedObservableCollection` is removed. `ItemGalleryViewModel.Items` is keyed by `ISortable.Id` and uses `ReplaceRange`.
- Tests: new project `tests/CodeSoupCafe.Maui.Tests` (net10.0, xunit, FluentAssertions 8.2.0). The library has a plain `net10.0` target for it. This is the Microsoft pattern for testing a MAUI library. The free-friend tests were ported. New tests replay every notice on a copy and check that the copy equals the collection at that moment.
- Version 3.0.0. 2.0.0 is already released. This release breaks the public API (`RangedObservableCollection` removed, gallery menu API changed), so semantic versioning needs a new major version.
- `upload-to-nuget.ps1` reads `<Version>` from the csproj. The package path no longer has a hard-coded version.

Open: the user builds every platform target. Only `net10.0` was compiled here (by the test run).
