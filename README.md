<p align="center">
  <img src="assets/banner.svg" alt="CodeSoupCafe.Maui" width="720" />
</p>

<h3 align="center">Controls that ship in real .NET MAUI apps. Menus, canvases, lists, calendars and QR sharing, ready for your app.</h3>

<p align="center">
  <a href="https://www.nuget.org/packages/CodeSoupCafe.Maui"><img src="https://img.shields.io/nuget/v/CodeSoupCafe.Maui?label=NuGet&color=512BD4" alt="NuGet" /></a>
  <img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10" />
  <img src="https://img.shields.io/badge/platforms-Android%20%7C%20iOS%20%7C%20macOS%20%7C%20Windows-444" alt="Platforms" />
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-AAL-blue" alt="License: AAL" /></a>
</p>

<table>
  <tr>
    <td width="33%" align="center"><a href="assets/media/sample-navigation-menu.mp4"><img src="assets/media/sample-navigation-menu.webp" alt="A navigation menu folds into a swipeable strip when a page opens" /></a></td>
    <td width="33%" align="center"><a href="assets/media/sample-vector-canvas.mp4"><img src="assets/media/sample-vector-canvas.webp" alt="A vector floor plan zooms to each room while two minimaps follow" /></a></td>
    <td width="33%" align="center"><a href="assets/media/sample-fast-scroll.mp4"><img src="assets/media/sample-fast-scroll.webp" alt="A fast scroll bar drags through hundreds of rows with a letter bubble" /></a></td>
  </tr>
  <tr>
    <td align="center"><sub>The menu folds into a strip when a page opens. Swipe the strip for the next page.<br/><code>NavigationMenu</code> · <code>NavigationMenuStrip</code></sub></td>
    <td align="center"><sub>Zoom to a room, pan, and tap the minimap. The drawing stays sharp.<br/><code>VectorCanvasView</code> · <code>VectorMinimapView</code></sub></td>
    <td align="center"><sub>Drag from A to Z. Tiles draw when the list stops, and the next page loads at the end.<br/><code>FastScrollBar</code> · <code>ScrollSettleBehavior</code></sub></td>
  </tr>
</table>

## Why CodeSoupCafe.Maui

- **One look, light and dark.** Merge one theme. Change any color or style by its key.
- **Fast lists.** Tiles draw once. Paging waits until the list stops. A fast scroll bar jumps through thousands of rows.
- **Sharp at any zoom.** The vector canvas pinches, pans and hit-tests any SVG or MAUI drawing.
- **Adapts to the screen.** The menu changes between icons, rows and cards to fit its width. That covers phones, foldables, tablets and desktops.
- **Plain MAUI.** XAML or C#, MVVM friendly, no custom renderers to learn.

## What's inside

|                                                                                                   |                                                                                                                                                                                                                                                                                                                            |
| ------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| <img src="assets/screenshots/sample/navigation-menu.png" alt="Navigation menu" width="380" />     | **Navigation menu**<br/>One menu item in three sizes: compact, row and card. A list that picks its size from its width, a swipeable strip, and a menu that folds into a strip when the user opens a page. Pins included.<br/><sub>`NavigationMenu` · `NavigationMenuList` · `NavigationMenuStrip` · `NavigationLink`</sub> |
| <img src="assets/screenshots/sample/popover-menu.png" alt="Popover menu" width="380" />           | **Popover menu**<br/>One menu per page, next to a button or under the finger. It moves back to its anchor after a rotation, an unfold or a resize.<br/><sub>`ActionMenuOverlay`</sub>                                                                                                                                      |
| <img src="assets/screenshots/sample/vector-canvas.png" alt="Vector canvas" width="380" />         | **Vector canvas**<br/>Any SVG or MAUI `IDrawable` with pinch, pan, tap zoom, tap select, overlays and a minimap. It stays sharp at every zoom.<br/><sub>`VectorCanvasView` · `VectorMinimapView`</sub>                                                                                                                     |
| <img src="assets/screenshots/sample/lists.png" alt="Lists" width="380" />                         | **Lists that stay smooth**<br/>A scroll settle gate for paging, a fast scroll bar with a letter bubble, and tiles that draw once.<br/><sub>`ScrollSettleBehavior` · `FastScrollBar` · `SnapshotCanvasView` · `ObservableRangeCollection`</sub>                                                                             |
| <img src="assets/screenshots/sample/calendar-month.png" alt="Calendar" width="380" />             | **Calendar**<br/>Month, week and day views with colored events. Tap events and days, and load events for the range on screen.<br/><sub>`CalendarView`</sub>                                                                                                                                                                |
| <img src="assets/screenshots/sample/qr-share.png" alt="QR share" width="380" />                   | **QR share kit**<br/>Signed, compressed payloads in a branded QR code. A share popup and a camera scanner that checks the signature.<br/><sub>`ShareQrPopup` · `QrScannerPage` · `SharePayloadCodec`</sub>                                                                                                                 |
| <img src="assets/screenshots/sample/icons-and-buttons.png" alt="Icons and toggles" width="380" /> | **Icons, toggles and help**<br/>SVG icons and buttons, segmented toggle cards, and a corner notch that explains a setting.<br/><sub>`SvgIcon` · `SvgButton` · `CardToggleView` · `ToggleIconButton` · `InfoNotch`</sub>                                                                                                    |
| <img src="assets/screenshots/sample/reflection-banner.png" alt="Banner and popups" width="380" /> | **Banner and popups**<br/>A mascot and title with a glowing intro and a mirror reflection. A busy popup that runs your work.<br/><sub>`ReflectionTextView` · `BusyPopup`</sub>                                                                                                                                             |

Full API and examples: **[docs/controls.md](docs/controls.md)**.

## Quick start

```shell
dotnet add package CodeSoupCafe.Maui
```

```csharp
// MauiProgram.cs
builder
  .UseMauiApp<App>()
  .UseMauiCommunityToolkit()
  .UseSkiaSharp()
  .UseCodeSoupCafeMaui();
```

```xml
<!-- App.xaml -->
<ResourceDictionary.MergedDictionaries>
  <styles:CodeSoupCafeTheme xmlns:styles="clr-namespace:CodeSoupCafe.Maui.Resources.Styles;assembly=CodeSoupCafe.Maui" />
</ResourceDictionary.MergedDictionaries>
```

```xml
<!-- Any page -->
<controls:NavigationMenu Items="{Binding MenuItems}" SelectedItem="{Binding Selected, Mode=TwoWay}">
  <controls:NavigationMenu.Header>
    <drawing:ReflectionTextView MascotSource="mascot.svg" Text="My App" />
  </controls:NavigationMenu.Header>
</controls:NavigationMenu>
```

## Try the showcase

The [showcase sample](samples/AgentUI.Sample) has one page per control. It needs no server, no keys and no network.

```shell
dotnet build samples/AgentUI.Sample -t:Run -f net10.0-android
```

## Agent UI preview

Two more packages in this repo draw [A2UI](https://a2ui.org) agent surfaces with native MAUI controls: `CodeSoupCafe.A2UI.Core` and `CodeSoupCafe.Maui.AgentUI`. The catalog is open, so your own controls can be agent components. They are a preview. See [docs/controls.md](docs/controls.md#agent-ui-a2ui).

## Requirements

- .NET 10 with the MAUI workload
- Android 5.0 (API 21), iOS 14.2, Mac Catalyst 14, Windows 10 (19041) or later
- Uses ReactiveUI, SkiaSharp, Svg.Skia and CommunityToolkit.Maui

## Contribute

```shell
dotnet test tests/CodeSoupCafe.Maui.Tests
```

The library also builds for plain `net10.0`, so the tests run with no device.

## License

Version 3.0.0 and later use the [Attribution Assurance License](LICENSE) (SPDX `AAL`). Version 2.x and earlier stay under the MIT license.

The AAL requires visible credit. Each time an app that uses this library starts, it must show this information in a prominent place, such as a splash screen or a banner:

- Name: CodeSoupCafe, LLC
- Professional identification: Developer of CodeSoupCafe.Maui controls
- URL: <https://github.com/codesoupcafe/CodeSoupCafe.Maui>

Apps must also include the [LICENSE](LICENSE) text in their documentation.
