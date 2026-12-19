# CodeSoupCafe.Maui

Controls for .NET MAUI apps: menus, vector canvases, lists, calendars and QR sharing. They run on Android, iOS, macOS and Windows.

![A navigation menu folds into a swipeable strip when a page opens](https://raw.githubusercontent.com/codesoupcafe/CodeSoupCafe.Maui/main/assets/media/sample-navigation-menu.webp)

## Why use it

- **One theme, light and dark.** Merge one theme. Change any color or style by its key.
- **Fast lists.** Tiles draw once. Paging waits until the list stops.
- **Sharp at any zoom.** The vector canvas zooms, pans and hit-tests any SVG or MAUI drawing.
- **Adapts to the screen.** The menu changes between icons, rows and cards to fit its width.
- **Plain MAUI.** Use XAML or C#. The controls work with MVVM.

## Controls

| Area | Types | What you get |
| --- | --- | --- |
| Navigation menu | `NavigationMenu`, `NavigationMenuList`, `NavigationMenuStrip` | A menu that folds into a swipeable strip when a page opens. It supports pins. |
| Popover menu | `ActionMenuOverlay` | One menu per page, next to a button or under the finger. |
| Vector canvas | `VectorCanvasView`, `VectorMinimapView` | Pinch, pan, tap zoom, tap select, overlays and a minimap. |
| Lists | `ScrollSettleBehavior`, `FastScrollBar`, `SnapshotCanvasView` | A scroll gate for paging, a fast scroll bar, and tiles that draw once. |
| Calendar | `CalendarView` | Month, week and day views with colored events. |
| QR share kit | `ShareQrPopup`, `QrScannerPage`, `SharePayloadCodec` | Signed payloads in a QR code, a share popup and a camera scanner. |
| Icons and toggles | `SvgIcon`, `SvgButton`, `CardToggleView`, `InfoNotch` | SVG icons and buttons, toggle cards, and a corner notch for help. |
| Banner and popups | `ReflectionTextView`, `BusyPopup` | An animated title with a reflection, and a popup that runs your work. |

## Quick start

Install the package:

```shell
dotnet add package CodeSoupCafe.Maui
```

Register the library in `MauiProgram.cs`:

```csharp
using CodeSoupCafe.Maui.Hosting;
using CommunityToolkit.Maui;
using SkiaSharp.Views.Maui.Controls.Hosting;

builder
  .UseMauiApp<App>()
  .UseMauiCommunityToolkit()
  .UseSkiaSharp()
  .UseCodeSoupCafeMaui();
```

Merge the theme in `App.xaml`:

```xml
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.MergedDictionaries>
      <styles:CodeSoupCafeTheme xmlns:styles="clr-namespace:CodeSoupCafe.Maui.Resources.Styles;assembly=CodeSoupCafe.Maui" />
    </ResourceDictionary.MergedDictionaries>
  </ResourceDictionary>
</Application.Resources>
```

Add a control to a page:

```xml
<controls:NavigationMenu
    xmlns:controls="clr-namespace:CodeSoupCafe.Maui.Controls;assembly=CodeSoupCafe.Maui"
    Items="{Binding MenuItems}"
    SelectedItem="{Binding Selected, Mode=TwoWay}" />
```

The QR scanner page also needs `.UseBarcodeScanning()` and the camera permission.

## Requirements

- .NET 10 with the MAUI workload
- Android 5.0 (API 21), iOS 14.2, Mac Catalyst 14, or Windows 10 (19041), or later

## Documentation and feedback

- [Control reference](https://github.com/codesoupcafe/CodeSoupCafe.Maui/blob/main/docs/controls.md): the full API with examples
- [Showcase sample](https://github.com/codesoupcafe/CodeSoupCafe.Maui/tree/main/samples/AgentUI.Sample): one page per control
- [Issues](https://github.com/codesoupcafe/CodeSoupCafe.Maui/issues): report a bug or ask for a feature
- [Source code](https://github.com/codesoupcafe/CodeSoupCafe.Maui)

## License: your app must show a credit

Version 3.0.0 and later use the [Attribution Assurance License](https://github.com/codesoupcafe/CodeSoupCafe.Maui/blob/main/LICENSE) (SPDX `AAL`). Version 2.x and earlier stay under the MIT license.

Each time your app starts, it must show this credit in a prominent place, such as a splash screen, an About banner or a startup banner:

> Uses CodeSoupCafe.Maui controls by CodeSoupCafe, LLC — https://github.com/codesoupcafe/CodeSoupCafe.Maui

Your app must also include the license text in its documentation.
