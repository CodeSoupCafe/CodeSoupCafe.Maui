---
status: in-progress
created: 2026-11-22
priority: high
tags:
- skiasharp
- svg
- canvas
- gestures
- minimap
depends_on:
- 004-svg-icon-and-snapshot-canvas
created_at: 2026-11-22T01:13:57.777463400Z
updated_at: 2026-11-22T15:16:32.457182800Z
transitions:
- status: planned
  at: 2026-11-22T15:16:32.369800700Z
- status: in-progress
  at: 2026-11-22T15:16:32.457182800Z
---
# Vector canvas view - any SVG or picture, pinch zoom, pan, minimap, hit test, overlays

## Problem

The library draws SVG only as small fixed icons (`SvgIcon`, `SvgButton`). Apps also need a full view for any vector content: diagrams, maps, floor plans, charts, drawings. The user must zoom with two fingers, pan, zoom with one finger, see where they are on a minimap, and tap an element to select it.

The math already exists in the library but no view puts it together:

- `SvgPictureCache` - parse once, SHA-256 key.
- `FitMatrix` - scale and center math.
- `TouchManipulationManager` - one-finger and two-finger matrix for pan, scale, rotate.
- `TapZoomGestureRecognizer` - tap, press again, slide to zoom. A pure state machine.
- `ZoomCanvasCommand`, `ZoomToFitIconState`, `SetCrossHairCommand`.

## Goal

`VectorCanvasView` and `VectorMinimapView` in `CodeSoupCafe.Maui`. They show any vector source with gestures, a shared viewport, hit testing, and overlays. The views are general MAUI controls and do not depend on A2UI. Spec 011 wraps them as an A2UI catalog component.

## Non-goals

- No editing of the SVG (no drag of elements, no path edit).
- No PDF in this spec. A PDF page source can be a later `IVectorSource`.
- No raster image pyramid (deep zoom tiles).
- No MAUI major upgrade (MAUI 11). Only the MAUI 10 patch that the Skia packages need.

## Package baseline (slice 0)

The library and the apps move to the newest stable Skia stack. Checked on nuget.org on 2026-11-21:

| Package | Now | Target | Why |
| --- | --- | --- | --- |
| SkiaSharp | 3.116.1 | 4.157.0 | Newest stable |
| SkiaSharp.Views.Maui.Controls | 3.116.1 | 4.157.0 | Targets MAUI 10.0.110 and net10.0-android36, ios26, maccatalyst26, windows |
| Svg.Skia | 4.8.0 | 5.2.3 | Newest stable; needs SkiaSharp 4.148.0 or later; has the newer hit test API |
| Microsoft.Maui.Graphics.Skia | not used | 10.0.130 | For `DrawableVectorSource`; needs SkiaSharp 4.150.1 and MAUI Graphics 10.0.130 |
| Microsoft.Maui.Controls (`MauiVersion` in the host app) | 10.0.110 | 10.0.130 | Same MAUI patch as Graphics.Skia, in both repos |

Facts from the check:

- No third-party package in either repo pins SkiaSharp 3. Only our own projects do: `CodeSoupCafe.Maui`, and the app, test, and tool projects of the host app.
- SkiaSharp 4 breaks at compile time on the old `SKPaint` text members (they are `Obsolete` errors; use `SKFont`). Neither repo uses them.
- SkiaSharp 4 changes `new SKFont()`: it has no lazy default typeface, so measure returns 0. Use `new SKFont(SKTypeface.Default)`. Neither repo uses the bare form.
- `new SKPaint().Typeface` is now `SKTypeface.Default`, not null. Neither repo checks for null.
- `DrawBitmap` and `SetMatrix` still exist. The library uses them in `QrCodeImageFactory` and `SvgIcon`; the host app uses them in its own QR code factory.
- `Microsoft.Maui.Graphics.Skia` 10.0.120 and later already depend on SkiaSharp 4. Decision (user, 2026-11-21): adopt it, and move MAUI from 10.0.110 to 10.0.130 in both repos in slice 0.

Slice 0 steps: bump the packages and MAUI, build, run the filtered Skia tests (`SvgPictureCacheTests`, `FitMatrixTests`, `SnapshotCanvasViewTests`, `ToggleIconButtonTests`), the user checks icons, QR codes, and the reflection banner on a device. Native assets change too, so a Release build on a device is part of the check.

## Design

```mermaid
flowchart LR
  S[IVectorSource<br/>SVG, app file, inline markup, SKPicture, MAUI IDrawable] --> D[VectorDocument<br/>picture, bounds, optional hit tester]
  D --> V[VectorCanvasView]
  D --> M[VectorMinimapView]
  P[VectorViewport<br/>scale, center, rotation in picture space] <--> V
  P <--> M
  G[IVectorGesture chain<br/>pinch, pan, tap zoom, double tap, wheel, rotate] --> P
  O[IVectorOverlay list<br/>selection, crosshair, grid] --> V
```

### Sources (Strategy)

- `IVectorSource.LoadAsync(CancellationToken)` returns a `VectorDocument`.
- `VectorDocument` holds the `SKPicture`, the picture bounds, a content hash, and an optional `IVectorHitTester`.
- `SvgVectorSource` - from bytes, an app package file, or inline SVG markup. It uses `SvgPictureCache`, which then returns the `SKSvg` too, so hit testing works.
- `PictureVectorSource` - any `SKPicture` an app records, for example a chart. It has no hit tester.
- `DrawableVectorSource` - any MAUI `IDrawable`. It records the drawable into an `SKPicture` through the `SkiaCanvas` of `Microsoft.Maui.Graphics.Skia`. An existing `GraphicsView` chart gets zoom, pan, and minimap with no rewrite of its drawing code.
- `IVectorSourceResolver` - turns a source string into an `IVectorSource`. The app registers which forms are allowed. A web URL is off by default, so an app decides if the view may use the network.
- Hit testing is a capability, not a type switch: a document has a hit tester or it does not.

### Viewport (Observer)

- `VectorViewport` is a ReactiveUI object: `Scale`, `CenterX`, `CenterY`, `Rotation`, `MinimumScale`, `MaximumScale`.
- The values are in picture space. They do not change when the view size changes, so the same viewport can be saved, sent to an agent, or shared between the canvas and the minimap.
- `VectorViewportMath` is pure: fit, zoom at a pivot, pan, clamp, rotate, view-to-picture and picture-to-view points. It reuses `FitMatrix` and the `TouchManipulationManager` matrix math. It is fully unit tested.
- Commands on the viewport: `ZoomToFit`, `ZoomTo(SKRect)`, `ZoomToElement(id)` (with a hit tester), `Reset`.
- While a gesture is active, the gesture owns the viewport. Writes from outside (an agent, a binding) wait and apply on the touch release event.

### Canvas view

- `VectorCanvasView : SKCanvasView`. It draws the picture with the viewport matrix on every paint. The picture is vector, so it stays sharp at every scale.
- Input comes from SkiaSharp touch events (`EnableTouchEvents`): many touch ids on phones, mouse and wheel on Windows and Mac. One input path for all platforms.
- Bindable properties: `Source` (string, through the resolver), `Document`, `Viewport`, `SelectedElementId` (two-way), `Gestures`, `Overlays`, `ShowMinimap`, `MinimapCorner`.
- Events: `ElementTapped(elementId, picturePoint)`, `ViewportChanged`.
- A newer `Source` wins over a late load, as in `SvgIcon`. Load failures go to `ILogger<VectorCanvasView>`.

### Gestures (Chain of Responsibility)

- `IVectorGesture` gets each touch and returns handled or not handled. The first gesture that handles a touch owns it until release.
- Built in: `PinchZoomGesture` (two fingers, scale at the pivot), `PanGesture` (one finger drag), `TapZoomGesture` (wraps `TapZoomGestureRecognizer`), `DoubleTapZoomGesture` (zoom in at the tap, zoom out at the maximum), `WheelZoomGesture` (wheel or trackpad at the pointer), `RotateGesture` (opt-in), `TapSelectGesture` (hit test, sets `SelectedElementId`, raises `ElementTapped`).
- An app adds, removes, or orders gestures with a list. There is no mode enum to switch on.
- Convention over configuration: with no `Gestures` set, the view uses the default list (pinch, pan, tap zoom, double tap, wheel, tap select). An app needs no setup for the usual case.
- `RotateGesture` is not in the default list. An app that wants rotation adds it to its list. Decision (user, 2026-11-22): rotation is optional while only one app uses it.

### Overlays (Decorator over the drawing)

- `IVectorOverlay.Draw(SKCanvas, VectorDrawContext)` runs after the content. The context gives the viewport matrix, the view size, and the document.
- Built in: `SelectionOverlay` (outline of the selected element bounds), `CrosshairOverlay` (from `SetCrossHairCommand`), `GridOverlay`.

### Minimap

- `VectorMinimapView : SKCanvasView`. It shares the `Document` and `Viewport` with the canvas.
- It draws the whole picture fitted, plus the visible rectangle of the canvas.
- Drag the rectangle to pan. Tap to center there.
- The fitted thumbnail is cached as an `SKImage`. The key is the document content hash plus the pixel size.
- The canvas can host a minimap in a corner (`ShowMinimap`), or the app can place a `VectorMinimapView` anywhere.

### Performance

- Each paint replays the `SKPicture` with one matrix. Picture replay is the cheap path for vector content in Skia.
- Slice 4 measures large SVGs (many thousands of paths) on a device, with repeats and a random order. Only if a measured frame time is too slow does a raster fallback come in: while a gesture is active, draw the last frame image with the delta matrix, and draw the picture again when the touch is released. The trigger is the release event, never a timer.

### Rules that apply

- Cache keys are content hashes.
- ILogger only.
- No sync foreground checks. Loads run off the UI thread; the view updates on the main thread.
- Explicit enum values. No abbreviations.
- Prefer the maintained package: Svg.Skia for parse and hit test, Microsoft.Maui.Graphics.Skia for `IDrawable` recording.

## Slices

0. **Package baseline.** SkiaSharp 4.157.0, Svg.Skia 5.2.3, Microsoft.Maui.Graphics.Skia 10.0.130, and MAUI 10.0.130 in the library and in the host app (app, tests, and its tool project). See "Package baseline".
1. **Viewport math and document.** `VectorViewport`, `VectorViewportMath`, `IVectorSource`, `SvgVectorSource`, `PictureVectorSource`, `DrawableVectorSource`, resolver. Unit tests for fit, zoom at a pivot, pan clamp, point mapping, and rotation.
2. **Canvas and gestures.** `VectorCanvasView`, the gesture chain, the built-in gestures, `ElementTapped`, `SelectedElementId`. Tests for the gesture chain with recorded touch sequences.
3. **Minimap and overlays.** `VectorMinimapView`, the thumbnail cache, `SelectionOverlay`, `CrosshairOverlay`, `GridOverlay`.
4. **Measure.** Large SVG benchmark on a device by the user, with repeats and a random order. Decide on the raster fallback from the numbers.

## Test plan

- Pure math and gesture chain: xUnit in `CodeSoupCafe.Maui.Tests`.
- Hit test: fixture SVGs with known element ids and points.
- `DrawableVectorSource`: record a known `IDrawable` and compare the picture bounds.
- Device checks (pinch, wheel, minimap drag) are the user's.

## Open questions

None.

## Progress

- 2026-11-21: Spec created. Related: 004 (SVG icon and snapshot canvas), 011 (A2UI renderer wraps this view as the `VectorCanvas` catalog component).
- 2026-11-21: The user chose the newest supported Skia stack. Slice 0 added with the nuget.org check. Svg.Skia 5.2.3 removes the 4.8.0 hit test question. `DrawableVectorSource` added, so MAUI `GraphicsView` charts work with no rewrite.
- 2026-11-21: User decision: adopt `Microsoft.Maui.Graphics.Skia` 10.0.130 and move both repos to MAUI 10.0.130 in slice 0. No code change yet; spec only.
- 2026-11-22: User decision: `RotateGesture` stays opt-in while only one app uses it. The default gesture list needs no setup (convention over configuration). Open question closed.
- 2026-11-22: Slice 0 done in the library. SkiaSharp and SkiaSharp.Views.Maui.Controls 4.157.0, Svg.Skia 5.2.3, Microsoft.Maui.Graphics.Skia 10.0.130, Microsoft.Maui.Controls 10.0.130, test natives 4.157.0. The 31 filtered Skia tests pass with no code change. Restore now warns NU1608: `Xamarin.AndroidX.Tracing.Tracing.Ktx` 1.3.0.2 wants Tracing below 1.3.1, but 2.0.0 resolves. The Android device check must cover this. The host app takes the bump in its own repo, because it uses the library as a NuGet package.
- 2026-11-22: Slice 1 done. Code in `Graphics/Vector/`. Decisions:
  - `VectorViewportState.Scale` is a multiple of the fit scale. 1 shows the whole picture. Default limits are 1 to 32.
  - Every viewport change is a view-space matrix on the current view matrix, read back with `FromMatrix`. Pinch, pan, and rotate matrices from `TouchManipulationManager` plug straight in. A scale past a limit is corrected around the gesture pivot, so the point under the fingers stays put. The center stays inside the picture bounds.
  - `FitMatrix.MaxScaleRatio` is the one fit formula; the viewport math calls it.
  - `SvgPictureCache.GetOrParseEntry` returns the `SKSvg` and its hash. `SvgVectorHitTester` uses `HitTestTopmostElement` (walks up to the nearest id) and `TryGetRetainedSceneNodeById(...).TransformedBounds`. It locks `SKSvg.Sync`, because the cache shares the parse.
  - The resolver is a list of `IVectorSourceForm` (inline markup, `CscIcons`, app package file). `WebSvgSourceForm` exists but is not in the default list.
  - Viewport commands (`ZoomToFit`, `ZoomToElement`) and the gesture-owns-the-viewport rule need the view size, so they move to slice 2.
  Tests: `VectorViewportMathTests` (12) and `VectorSourceTests` (11) pass.
- 2026-11-22: Slice 2 done. `Controls/VectorCanvasView.cs`, `Graphics/Vector/VectorGestureChain.cs`, `Graphics/Vector/VectorGestures.cs`. Decisions:
  - The chain offers each touch to the gestures in order. A gesture returns `NotHandled`, `Handled`, or `Owned`. The first `Owned` owns the sequence until the last pointer is up, and the other gestures get `Cancel`. When the owner returns `NotHandled`, the others get the touch, so a second finger moves from pan or tap zoom to pinch.
  - The chain tracks the pointers (press, previous, and current location, past the slop or not). Pan, pinch, and tap select read them and keep no touch state of their own.
  - Default order: pinch, tap zoom, pan, double tap, wheel, tap select. Tap zoom must come before pan, so it claims the second press of a double tap.
  - `DoubleTapZoomGesture` reads only releases. The second press of a double tap is held by tap zoom; its release passes on, and double tap zooms by 2 at the tap. At the maximum scale it zooms out to fit.
  - Two-finger math is `VectorViewportMath.TwoFingerChange` (midpoint pan, distance zoom, angle only for `RotateGesture`). `TouchManipulationManager` is not used: in scale-only mode it pivots on the other finger and drops the sideways part, so two fingers could not pan. With rotation the result is the exact similarity of the finger pair.
  - `RotateGesture` is pinch plus rotation. Put it before `PinchZoomGesture` or in its place.
  - The gesture rule is on the viewport: `BeginGesture()` returns a lease. While a lease is open, `Apply` keeps the last state and applies it when the last lease ends. Gestures write with `ApplyFromGesture`. The minimap (slice 3) uses the same lease.
  - A new document fits, unless a state was applied since the last document (a restore, or an agent that sends source and viewport together). `VectorViewport.AppliedStateVersion` tells them apart.
  - Viewport commands are on the view, because they need the view size: `ZoomToFit` (keeps rotation), `Reset` (no rotation), `ZoomToRect`, `ZoomToElement`. The last two return false with no document or no size yet.
  - A redraw and `ViewportChanged` run once per main-thread turn, from any thread.
  - Thresholds are in device-independent units (`VectorGestureDefaults`): slop 8, double tap 300 ms and 40 radius, one slide of 100 doubles the scale, 1.2 per wheel notch.
  Tests: `VectorGestureChainTests` (14) with recorded touch sequences. All 37 vector tests pass. Device checks (pinch, wheel, tap zoom feel) are the user's, in the sample app of spec 011 slice 2.
- 2026-11-22: Code review fixes in slice 2 (40 vector tests pass):
  - The viewport gate (lease count and waiting state) is locked, so `Apply` is safe from any thread.
  - A release always clears its pointer and ends the sequence, even when a gesture throws. `Cancel` ends the lease and applies the waiting state.
  - The view ends its gesture and drops its viewport subscription when its handler goes away, and subscribes again when it comes back. It captures the main dispatcher at construction.
  - `ZoomToFit`, `Reset`, and `ZoomToRect` are the view's own commands, so the next document still fits.
  - Double tap measures from the first release to the second press, as tap zoom does, so a slow second tap still zooms.
  - The pinch scale limit corrects around the finger midpoint.
  - An empty `Source` clears the document.
  - Open for slice 3: `SelectionOverlay` draws the selected element; the selection is not cleared on a new document.
- 2026-11-22: Slice 3 done. `Graphics/Vector/VectorOverlays.cs`, `Graphics/Vector/VectorMinimap.cs`, `Graphics/Vector/CoalescedMainThreadAction.cs`, `Controls/VectorMinimapView.cs`. Decisions:
  - `IVectorOverlay.Draw(SKCanvas, VectorDrawContext)` draws in view pixels after the content. The context has the document, the state, the picture-to-view matrix, the view size, the pixel density, and the selected id. An overlay that implements `INotifyPropertyChanged` redraws the canvas when it changes; the built-in ones are ReactiveUI objects. One overlay that throws is logged and the others still draw.
  - `Overlays` null uses the default list: `SelectionOverlay` only, so tap select shows what it selected. An empty list draws none. `SelectionOverlay` outlines the element bounds as four mapped corners, so a rotated view draws a rotated outline. `CrosshairOverlay` takes a `SetCrossHairCommand` (point in picture space, arm spans in device-independent units). `GridOverlay` draws lines at a picture spacing and doubles it until two lines are at least 8 units apart, and draws only the visible part.
  - The minimap needs the canvas size to draw its visible area, so `VectorViewport.ViewSize` is new (not part of `State`). The canvas writes it when it paints; the canvas does not count it as a viewport change.
  - `VectorMinimapLayout` is the pure geometry (fit box, corner box, visible quad). `VectorMinimapInteraction` is the touch logic: a press in the visible area drags it (picture delta), a press anywhere then a release with no move centers there. It holds a viewport lease from press to release, as a canvas gesture does. `VectorMinimapRenderer` draws the frame, the thumbnail, and the visible area. `VectorMinimapView` and the corner minimap of the canvas (`ShowMinimap`, `MinimapCorner`) share these three, so there is one minimap path.
  - The corner minimap is 30% of the shorter view side, at most 140 units, 12 units from the edges. A press in it while no canvas gesture runs belongs to the minimap until its release.
  - `VectorThumbnailCache` keeps one image per minimap. The key is the content hash plus the pixel size. The view frees it when its handler goes away.
  - A new document clears `SelectedElementId` only when the new document has no element with that id, so an agent can send the source and the selection together. This closes the slice 2 open item.
  - `CoalescedMainThreadAction` is the one "run once per main-thread turn" helper for the canvas redraw, the overlay redraw, and the minimap redraw.
  - The sample canvas page shows the corner minimap.
  Tests: `VectorMinimapTests` (13) and `VectorOverlayTests` (7). All 60 vector tests pass. The minimap drag and tap feel on a device are the user's checks.
- 2026-11-24: Device checks done (user). All checks of this spec pass.
