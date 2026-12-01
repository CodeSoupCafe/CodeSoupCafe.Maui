---
status: in-progress
created: 2026-11-12
priority: medium
tags:
- skiasharp
- svg
- canvas
depends_on:
- 002-library-baseline
parent: 001-shared-ui-extraction
created_at: 2026-11-12T21:48:23.724050Z
updated_at: 2026-11-12T22:12:54.671987100Z
transitions:
- status: planned
  at: 2026-11-12T21:48:29.906109700Z
- status: in-progress
  at: 2026-11-12T22:12:54.671987100Z
---
# SVG icon and snapshot canvas

## Problem

- Host app A `NavigationIcon` makes a new `SKSvg` and parses the stream on every `PaintSurface`. It uses SkiaSharp.Svg 1.60, which is deprecated and does not work with SkiaSharp 3.
- Host app B `SvgButton` caches the XML string only. Its SVG renderer is a hand-written parser (about 380 lines) that runs on every draw. The rules prefer a stable package over hand-written code.
- The host app A canvas tile has the best tile pattern: it draws once into a snapshot `SKImage` and draws the snapshot again when the surface is recreated. But it does not free the snapshot in `Dispose`, and the global `ImageLoadingState.ForceRedraw` broadcast redraws every live tile.

## Plan

### SvgIcon

- [x] Check Svg.Skia with context7 for a version that works with SkiaSharp 3.116.1. If none fits, stop and ask the user.
- [x] `SvgPictureCache`: parse once into an `SKPicture`. The key is a content hash of the SVG bytes (rule: cache keys are content hashes). The tint is applied at draw time with a color filter, so the key does not include it.
- [x] `SvgIcon` (SKCanvasView): `Source`, `TintColor`, `IconSize`. It draws the cached picture scaled and centered. The `MaxScaleCentered` math comes from host app A `LibraryExtensions`.
- [x] `SvgButton` = `SvgIcon` + command + pressed opacity, with the API from host app B.

### SnapshotCanvasView

- [x] An abstract SKCanvasView with one override, `DrawContent(SKCanvas, SKImageInfo)`. It keeps the snapshot and draws it again when the surface is recreated. `Invalidate()` drops the snapshot of this one view only.
- [x] Free the snapshot on unbind (BindingContext change), when the handler is removed, and in `Dispose`.
- [x] Draw only when not scrolling. The view reads the spec 005 scroll gate. It does not listen to a global broadcaster.

### Tests

- [x] The cache returns the same picture for the same bytes and parses once.
- [x] The snapshot is freed on unbind.

## Progress (2026-11-12)

- Svg.Skia version: no context7 tool was available, so the nuspec files on nuget.org were read for every 3.x and 4.x version.
  - 3.0.0 to 3.0.4 depend on SkiaSharp 3.116.1.
  - 3.0.5 to 4.8.0 lower the floor to SkiaSharp 2.88.9, so they run on 2.x and 3.x.
  - 4.9.0 and 4.9.1 need SkiaSharp 3.119.2. 5.x needs SkiaSharp 4.
  - Decision: Svg.Skia 4.8.0, the newest version that fits the 3.116.1 pin. To use 4.9+, the host apps must move to SkiaSharp 3.119.2 first.
- Files: `Graphics/SvgPictureCache.cs`, `Graphics/FitMatrix.cs` (the host app A `CreateMaxScaleCenteredMatrix` math), `Controls/SvgIcon.cs`, `Controls/SvgButton.cs`, `Controls/SnapshotCanvasView.cs`.
- `SvgPictureCache` keeps the `SKSvg` alive, because the `SKSvg` owns its picture. The key is the SHA-256 hex of the bytes.
- `SvgIcon` reads the file from the app package off the UI thread. It then gets the picture from the cache and draws it with `SetMatrix(TotalMatrix.PreConcat(fit))` and an `SrcIn` color filter for the tint. A newer `Source` wins over a late load. Failures go to `ILogger<SvgIcon>`.
- `SvgButton` keeps the host app B bindable API (`Source`, `TintColor`, `IconSize`, `Command`, `CommandParameter`, `PressedOpacity`, `Clicked`). It drops the per-button `SvgButtonViewModel`, because no host app B code outside the button uses it.
- `SnapshotCanvasView`: the spec's `Invalidate()` is named `InvalidateContent()`, so it does not look like a layout call. On `Loaded` it finds the gate with `ScrollSettleBehavior.FindFor(this)` and listens for `Settled`. While the list moves, it draws the old snapshot (stretched if the size changed) or nothing, and draws for real at the next settle. A new `BindingContext` drops the snapshot and asks for a new draw.
- Tests: `SvgPictureCacheTests` (3), `FitMatrixTests` (3), `SnapshotCanvasViewTests` (6) pass.
