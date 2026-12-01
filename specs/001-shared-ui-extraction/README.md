---
status: complete
created: 2026-11-12
priority: high
tags:
- umbrella
- ui
- skiasharp
- extraction
created_at: 2026-11-12T21:48:22.740377300Z
updated_at: 2026-11-23T02:08:38.931341200Z
completed_at: 2026-11-23T02:08:38.931341200Z
transitions:
- status: planned
  at: 2026-11-12T21:48:28.943821100Z
- status: complete
  at: 2026-11-23T02:08:38.931341200Z
---
# Shared UI extraction from the host apps

## Goal

Put the reusable UI parts of two host apps into CodeSoupCafe.Maui. Each part comes from the host app with the better version. Both host apps then use the library.

- **Host app A**: written by hand. Before this work its shared code is in `CodeSoupCafe.Infrastructure` and `CodeSoupCafe.Xamarin.Drawing`.
- **Host app B**: newer, written by AI, ReactiveUI 26, SkiaSharp 3.

## Best source for each part

| Part | Source | Reason |
|---|---|---|
| Popover menu | Host app B `ActionMenuOverlay` | The look the user chose. It needs to move to the correct place after a rotation or a resize (child spec 003). |
| SVG icon | Neither as it is | Host app A parses on every draw with SkiaSharp.Svg 1.60, which is deprecated. Host app B uses a hand-written parser. Use a maintained package and a cache (004). |
| Canvas tile | Host app A canvas tile | Draws once, keeps an `SKImage` snapshot, and draws the snapshot again when the surface is recreated (004). |
| Scroll settle | Host app B `ScrollSettleDetector` | Measures real scroll movement. Host app A uses fixed throttles (005). |
| What pauses while scrolling | Host app A's rule | Pause all list changes and heavy work, not only the loads (005). |
| Range collection | Host app B `ObservableRangeCollection` | Keyed by id, so existing rows are kept. The library version sends `Reset`, which rebinds every row (002). |
| Waveform view | Host app B | Already cheap to draw. It stays in that host app, because it is specific to that app. |
| Reactive layer | Host app B (ReactiveUI 26) | Host app A uses Redux, Splat, `GlobalBroadcaster`, and AppCenter, which was retired. |
| Chip, slider, stepper, progress bar, loading overlay | Host app B templates and stock MAUI | These were never moved. Host app B has a chip template on each page. Each goes in the library once, with an A2UI adapter (018). |
| Avatar, ring progress | Host app B | They stay in that host app, because they are specific to that app (user, 2026-11-22). |

## Order

1. The host app B fast-scroll crash fix ships first, in that app's repo. Spec 005 uses the gate that this fix proves.
2. 002 baseline, then 003, 004, and 005 in any order, then 006 adoption.

## Decisions (user, 2026-11-12)

- One shared popover menu. It has the host app B look, it stays simple, and it moves to the correct place after any rotation or resize.
- Use the central CodeSoupCafe.Maui (`C:\Projects\CodeSoupCafe.Maui`). Find and remove the CodeSoupCafe code in host app A that nothing uses.
- Fix the host app B crash first, as its own plan, then extract.

## Progress (2026-11-12)

- The user changed the order: build the shared modules in CodeSoupCafe.Maui now, and do not migrate host app B yet. The host app B fast-scroll fix is still planned.
- Specs 002, 003, 004, and 005 are built in this library. 53 unit tests pass on the `net10.0` target. The user builds the platform targets and does the on-device checks.
- The MoreMenu folder is archived in `archive/CodeSoupCafe.MoreMenu/` (user choice).
- Spec 006 (adoption in the host apps) has not started.
- Code review fixes:
  - The range collection checks "same instance" by reference, because `ItemState` overrides `Equals`.
  - A moved row that is a new instance gets a Move and then a Replace, so its view rebinds.
  - Duplicate keys in a `ReplaceRange` target throw an `ArgumentException`.
  - The scroll gate ignores a settle with `-1` indexes.
  - The menu runs one command per tap.
  - Smaller guards: a degenerate SVG, the press opacity, a disposed tile, and `PrivateAssets` on the source generator.
- Open (from review, not fixed):
  - A paused drag (finger down, no movement for two 80 ms ticks) counts as a settle. This is the host app B detector behavior.
  - A grouped `ItemsSource` counts groups, not rows, for the edge check.
  - After a rotation, a virtualized list can lay out its rows after the menu moves. Then the menu sits at the old row position. Check this on the device.
  - The menu has no style if the app does not merge `CodeSoupCafeTheme`.
  - FluentAssertions 8 needs a commercial license (the same as in host app B).

## Rules for every child spec

- Ask the user before code changes. Run only the filtered tests that changed. The user builds and deploys.
- One-line comments. ILogger only. Enums with explicit values. Border, not Frame. UI text in RESX.
- Do not revert the user's uncommitted work in this repo (for example the `CodeSoupCafe.MoreMenu/` folder and the csproj changes).
