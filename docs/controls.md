# CodeSoupCafe.Maui control reference

Back to the [README](../README.md). Every control here has a page in the [showcase sample](../samples/AgentUI.Sample).

- [Setup and theme](#setup-and-theme)
- [Navigation menu](#navigation-menu)
- [Popover menu](#popover-menu)
- [Icons, buttons and toggles](#icons-buttons-and-toggles)
- [Lists: scroll settle gate, fast scroll bar, snapshot tiles](#lists)
- [Vector canvas](#vector-canvas)
- [Calendar](#calendar)
- [QR share kit](#qr-share-kit)
- [Popups and banner](#popups-and-banner)
- [Agent UI (A2UI)](#agent-ui-a2ui)
- [Infrastructure and drawing](#infrastructure-and-drawing)

## Setup and theme

Register the library in `MauiProgram`:

```csharp
builder
  .UseMauiApp<App>()
  .UseMauiCommunityToolkit()   // BusyPopup and the share popup
  .UseSkiaSharp()              // every canvas control
  .UseCodeSoupCafeMaui();      // library handlers (namespace CodeSoupCafe.Maui.Hosting)
```

The QR scanner page also needs `.UseBarcodeScanning()` and the camera permission.

Merge the theme in `App.xaml`. The controls read their colors and styles with `DynamicResource`.

```xml
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.MergedDictionaries>
      <styles:CodeSoupCafeTheme xmlns:styles="clr-namespace:CodeSoupCafe.Maui.Resources.Styles;assembly=CodeSoupCafe.Maui" />
    </ResourceDictionary.MergedDictionaries>
  </ResourceDictionary>
</Application.Resources>
```

To change a color or a style, define the same key in your app resources. Each color has a `Light` and a `Dark` key.

| Area | Keys |
| --- | --- |
| Menu colors | `CscMenuSurface*`, `CscMenuText*`, `CscMenuStroke*`, `CscMenuShadow`, `CscIconTint*`, `CscMenuStripSurface*` |
| Menu item | `CscMenuItemStyle`, `CscMenuItemSelectedStyle`, `CscActionMenuItemStyle`, `CscMenuItemTitleStyle`, `CscMenuItemCaptionStyle`, `CscMenuStripChevronStyle`, `CscMenuItemSelected*`, `CscMenuItemCaption*`, `CscMenuItemStroke*`, `CscMenuItemSelectedStroke*` |
| Popover | `CscActionMenuStyle` (Border), `CscActionMenuLabelStyle` (Label) |
| Icons | `CscIconButtonStyle` (SvgButton), `CscIconStyle` (SvgIcon), `CscIconHighlightStyle` |
| Card toggle | `CscToggleCardStyle`, `CscToggleDividerStyle`, `CscToggleButtonOnStyle`, `CscToggleButtonOffStyle` |
| Info notch | `CscInfoNotchStyle`, `CscInfoNotchIconStyle`, `CscInfoNotchFill*` |
| Buttons and popups | `CscPrimaryButtonStyle`, `CscSecondaryButtonStyle`, `CscSecondaryButton*`, `CscAccent*`, `CscPopupSurface*`, `CscCaptionText` |
| Fast scroll | `CscFastScrollTrackStyle`, `CscFastScrollThumbStyle`, `CscFastScrollBubbleStyle`, `CscFastScrollBubbleLabelStyle` |
| Calendar | `CscCalendarStyle`, `CscCalendarSurfaceStyle`, `CscCalendarTitleStyle`, `CscCalendarArrowStyle`, `CscCalendarPickerChipStyle`, `CscCalendarPickerStyle`, `CscCalendarDay*Style`, `CscCalendarDayTemplate`, and the `CscCalendar*` colors |

The styles use the color keys as static resources. To change only a color, override the style that uses it.

## Navigation menu

`NavigationLink` is the one menu model: `Title`, `Icon` (a font glyph) or `IconSource` (a `CscIcons` constant or an app SVG), `IconStyle`, `Command`, `CommandParameter`, `AutomationId`, `IsSelected`. A glyph is drawn with the app Label style named by `IconStyle`, for example `NormalIcon`.

```csharp
var items = new ObservableCollection<NavigationLink>
{
  new(CscIcons.Share, "Share", ShareCommand),
  new() { Icon = IconStrings.Settings, IconStyle = LinkIconStyle.NavigationIcon, Title = "Preferences", Command = OpenPreferences },
};
```

| Part | Type | What it does |
| --- | --- | --- |
| Menu item | `NavigationMenuItem` | A card with an icon and a title in three sizes: Compact, Row, Card. |
| Menu list | `NavigationMenuList` | A vertical list of items. In Auto mode it picks the size from its own width. |
| Menu strip | `NavigationMenuStrip`, `TabSwipeHost` | Items in a horizontal row with chevrons and one selected item. A swipe on the content moves to the next item. |
| Menu switch | `NavigationMenu` | A header and a list until the user picks a link with content. Then a strip at the top with that content under it. |

**List.** `SizeMode="Auto"` measures its own width. Under `CompactMaxWidth` (96) the items are Compact. From `CardMinWidth` (360) up they wrap as Cards. Between, they are Rows. Cards fill each row: two per row until four fit, then as many as fit at 180. `ContentPadding` (`ListPadding` on `NavigationMenu`) keeps the items off the edge; the header keeps the full width. `SelectionMode="None"` leaves `Link.IsSelected` to the app, as a tool bar needs.

```xml
<controls:NavigationMenuList Items="{Binding Tools}" SizeMode="Compact" SelectionMode="None" ShowTitles="{Binding ShowIconLabels}" />
```

**Strip.** The tapped item is selected and scrolls into view. Put the page content in a `TabSwipeHost` whose swipe commands call `SelectNext` and `SelectPrevious`.

```xml
<controls:NavigationMenuStrip Items="{Binding Tabs}" SelectedItem="{Binding SelectedTab, Mode=TwoWay}" />
```

**Switch.** `NavigationMenu` shows `Header` and the list. A link with `CreateContent` set is a page: a tap collapses the menu to the strip and shows that view under it. A swipe on the content moves to the next link with content. A second tap on the selected link, `ExpandCommand`, or `SelectedItem = null` shows the list again. A link without `CreateContent` only runs its command. `IsCollapsed` is read only. `CardMinWidth` and `CompactMaxWidth` go to the list, for a narrow side panel that should still show cards.

```xml
<controls:NavigationMenu Items="{Binding MenuItems}" SelectedItem="{Binding Selected, Mode=TwoWay}" CardMinWidth="280">
  <controls:NavigationMenu.Header>
    <drawing:ReflectionTextView Text="My App" />
  </controls:NavigationMenu.Header>
</controls:NavigationMenu>
```

**The move.** On a tap, the header slides up with the list while the items fly into the strip. The content is built after the items land. It rises into place as it fades in. Back does the reverse. In a drawer, such as a Shell flyout, a sideways drag on the strip or the content scrolls or swipes, and the drawer stays open. A drag on the list still closes the drawer.

**Narrow screens.** Set `ShowsContentInPlace="False"` to keep the list when the user taps a link with content. The menu then raises `ContentRequested` with the link, and the app shows the content somewhere else, such as on a page. A change to false shows the list again. On that page, a second `NavigationMenu` can show the strip and the content. Set its `BackCommand` to leave the page: the back arrow runs it, and a second tap on the selected item does nothing.

```xml
<controls:NavigationMenu ShowsContentInPlace="{Binding IsWide}" ContentRequested="OnContentRequested" />
<controls:NavigationMenu Items="{Binding Tabs}" BackLink="{Binding Back}" BackCommand="{Binding LeavePageCommand}" />
```

**Pins.** Set `CanPin="True"` to show a pin on Row and Card items. Compact items and the strip show no pin. The pin is faded on an unpinned link and solid on a pinned link. A tap on the pin runs `PinCommand` with the link, and the item tap does not run. The app sets `IsPinned` and `PinOrder` and stores them. The list and the strip show pinned links first, by `PinOrder`, then the other links in source order (`NavigationMenuOrder.Arrange`). A swipe follows the same order.

```xml
<controls:NavigationMenu Items="{Binding MenuItems}" CanPin="True" PinCommand="{Binding TogglePinCommand}" />
```

## Popover menu

`ActionMenuOverlay` is one menu per page. Its rows are `NavigationLink` items in Row size. Put the overlay last in the page root grid, spanning every row.

```xml
<Grid RowDefinitions="Auto,*">
  ...
  <controls:ActionMenuOverlay x:Name="actionMenu" Grid.RowSpan="2" />
</Grid>
```

Open it from a button, a tap, or a point inside the anchor:

```csharp
actionMenu.Open(moreButton, items, context: moreButton);
actionMenu.Open(tappedEventArgs, rowView, items, context: message);
actionMenu.Open(pointInAnchor, editor, items, context: message);
```

The menu closes on a tap or drag outside it, and when the page disappears. After a rotation, an unfold, or a window resize, it moves back to its anchor. If the anchor is a recycled list cell that now shows another row, the menu closes.

## Icons, buttons and toggles

**SvgIcon and SvgButton** draw an SVG from the app package (`MauiAsset`), a `CscIcons` constant, or inline markup. Each SVG is parsed once and cached by a hash of its bytes. `SvgButton` adds a command and a press animation.

```xml
<controls:SvgButton Source="add_round_icon.svg" Command="{Binding AddCommand}" Style="{DynamicResource CscIconButtonStyle}" />
```

```csharp
new SvgIcon { Source = IconSvg.FromMaterialName("favorite"), IconSize = 32, TintColor = Colors.IndianRed };
```

**ToggleIconButton** is an on/off icon button with an optional title. On shows full; off shows faded. `Command` runs when it is off and the user taps it; `OffCommand` runs when it is on.

**CardToggleView** puts toggle buttons in one card with a divider between each pair. Use it as a segmented control. `IsTextAlwaysShown="True"` keeps the titles (put it in a horizontal `ScrollView` for narrow widths). Or set `RoomView` and `RoomMinimumWidth`: the titles then hide when the view beside the card gets too narrow, and the icons stay.

```csharp
var card = new CardToggleView { IsTextAlwaysShown = true };
card.Buttons.Add(new ToggleIconButton { Source = CscIcons.Pin, Text = "Pin" });
```

**InfoButton** is an info icon that shows its `Text` as help. **InfoNotch** is a colored corner triangle with an InfoButton in it. Put it in a row Grid. It sits in the row's top-right corner, or in the card's corner when the row is flush with the card. Its button is a 48x48 tap box (`InfoNotch.TapSide`) over the small icon. A phone sends no touch to the part of a view outside its parent, so when the notch loads it stretches its row, and each layout above it up to the card `Border`, into the parent's padding on the flush edges (`InfoNotch.StretchRowToCorner(row)`). The content stays in place, and the row then owns the corner. Give the row a right padding of `TapSide` minus the card's right padding, so the box never covers the row's controls.

## Lists

**ScrollSettleBehavior** tells when a CollectionView moves and when it settles, and runs paging commands at a settle near an edge. Remove `RemainingItemsThreshold`; the settle check replaces it.

```xml
<CollectionView ItemsSource="{Binding Recordings}">
  <CollectionView.Behaviors>
    <behaviors:ScrollSettleBehavior EdgeThreshold="5"
                                    IsPaging="{Binding IsPageLoading}"
                                    LoadNewerCommand="{Binding LoadNewerCommand}"
                                    LoadOlderCommand="{Binding LoadOlderCommand}" />
  </CollectionView.Behaviors>
</CollectionView>
```

- `IsMoving` is true from the first `Scrolled` event of a gesture until the list settles. Do not change the list or start heavy work while it is true.
- At a settle, `LoadNewerCommand` runs once when the first visible index is `EdgeThreshold` or less. `LoadOlderCommand` runs once when the last visible index is within `EdgeThreshold` of the end.
- A row hands its heavy load to `RequestLoad(item, load)`. The loads start at a settle, in visual order, at most half the visible rows at once, one start per 80 ms. A row that left the screen sees its token cancel.
- A page read outranks the row loads. The paging command runs before the first row load starts. Bind `IsPaging` to the flag that is true while a page read runs: no new row load starts until the flag turns false. A running row load goes on to its end; the gate never cancels it for a page. A paging command that finishes at once needs no flag.
- `SettledRange` is the visible range at the last settle. Load per-row data for that range only.
- `Phases` sends `ScrollPhase.Moving` and `ScrollPhase.Settled` once per gesture.
- The offset poll stops at the settle. Nothing runs while the list is idle.

**FastScrollBar** sits over a list's right edge. It reports a thumb fraction (0 = first row, 1 = last row) and shows the text the page gives it, such as a letter. It knows nothing about rows.

```csharp
list.Scrolled += (_, e) => { scrollBar.ShowAt(fraction); scrollBar.SetBubbleText(rows[e.FirstVisibleItemIndex].Name[..1]); scrollBar.HideSoon(); };
scrollBar.DragMoved += (_, fraction) => list.ScrollTo((int)Math.Round(fraction * (rows.Count - 1)), position: ScrollToPosition.Start, animate: false);
```

**SnapshotCanvasView** draws a tile once and keeps the image. Subclass it and draw in `DrawContent`.

```csharp
public sealed class ChartTile : SnapshotCanvasView
{
  protected override bool DrawContent(SKCanvas canvas, SKImageInfo info) { ... }
}
```

- Return false from `DrawContent` when the data is not ready. No snapshot is kept, and the next paint draws again.
- `EncodeSnapshot()` gives the last snapshot as PNG data, for example to share it.
- A recreated surface of the same size draws the snapshot again, with no new draw.
- A new `BindingContext` or `InvalidateContent()` drops the snapshot of this view only.
- Inside a list with a `ScrollSettleBehavior`, the tile waits for the settle before it draws.
- The snapshot is freed on unbind, when the handler is removed, and in `Dispose`.

**ObservableRangeCollection&lt;T&gt;** sends row notices, not `Reset`, so a CollectionView keeps its rows.

## Vector canvas

`VectorCanvasView` shows any SVG or picture with pinch, pan, tap zoom, double tap, mouse wheel and tap select. The picture replays with one matrix on each paint, so it stays sharp at every zoom.

```csharp
var canvas = new VectorCanvasView { Source = floorPlanSvg, ShowMinimap = true };
canvas.ElementTapped += (_, e) => Select(e.ElementId, e.PicturePoint);
```

- `Source` takes inline SVG markup, a `CscIcons` constant, or a package SVG file. A web URL resolves only when the app registers `WebSvgSourceForm`.
- `Document` takes any loaded source. `DrawableVectorSource` records a MAUI `IDrawable` once, so existing drawing code zooms with no change.
- `SelectedElementId` and `ElementTapped` use the SVG element ids (hit test through the Svg.Skia scene graph).
- `Overlays` draw over the picture each paint: the selection outline (default), a crosshair, and a grid that keeps its spacing readable at every zoom.
- `ShowMinimap` and `MinimapCorner` put a minimap in a corner. `VectorMinimapView` is the same minimap as its own view: bind its `Document` and `Viewport` to the canvas.
- `Gestures` sets the gesture chain (add rotation if you need it). `ZoomToFit()` and `Reset()` move the view. `ViewportChanged` and `InteractionEnded` report changes.

```csharp
canvas.Document = await new DrawableVectorSource(new BarChartDrawable(), new RectF(0, 0, 600, 400)).LoadAsync(CancellationToken.None);
```

## Calendar

`CalendarView` shows a month, a week, or one day's events, styled by the library theme.

```csharp
var calendar = new CalendarView { Mode = CalendarViewMode.Month, Events = events };
calendar.EventTapped += (_, calendarEvent) => Open(calendarEvent);
calendar.DayTapped += (_, e) => ShowDay(e.Start);
calendar.ShownRangeChanged += (_, e) => LoadEvents(e.Start, e.End);
```

- `CalendarEvent(Id, Title, Start, End, Color, Description)`. An event with no `End` is all day.
- `SelectedDate` is the selected local day. Day mode shows its events.
- `ShownDate` is the month or week on screen. `Culture` and `FirstDayOfWeek` set the format.
- `ShownRangeChanged` is the time to load events for the days on screen.

## QR share kit

Share data from one device to another with a signed QR code.

- `QrCodeImageFactory` draws a branded QR PNG (`QrCodeBrand`: a frame color and an icon badge outside the quiet zone).
- `ShareSigner` signs with this device's P-256 key (kept in `SecureStorage`) and verifies a payload from any device.
- `SharePayloadCodec` packs a signed, Brotli-compressed payload and decodes it with a `ShareTrustStatus`. A bad signature decodes as Tampered.
- `ShareQrPopup` shows the QR code with share buttons. `QrScannerPage` is a modal camera page that hands each code to your handler.

```csharp
var codec = new SharePayloadCodec(new ShareSigner(SecureStorage.Default, "share-key"), formatVersion: 1);
var payload = await codec.EncodeAsync(body, cancellationToken);
await ShareQrPopup.ShowAsync(this, new ShareQrRequest("Share", "Scan it on another device", payload, "share.png", fileActions), qrFactory, cancellationToken);
await QrScannerPage.ScanAsync(Navigation, code => HandleAsync(codec.TryDecode(code.RawBytes)), "Point the camera at a QR code.");
```

## Popups and banner

**BusyPopup** blocks the page with a spinner and a message while work runs. A tap outside or the back button does not close it.

```csharp
var result = await BusyPopup.RunAsync(this, "Working…", () => Task.Run(DoWork));
```

**ReflectionTextView** draws an optional mascot (`MascotSource`) and a title on a surface line, with a blurred mirror under both. `PlayIntro()` fades the mascot and the text in with a white glow. The text slides from left to right as it fades in, and its glow and reflection move with it. Then the reflection shows from the surface line down. `TextSlideDistance` sets how far left the text starts (default 24, 0 keeps it still). `IntroLength` sets the intro length in milliseconds (default 1600). `WaitsForIntro="True"` keeps the view empty until `PlayIntro` runs. Call `PlayIntro` the first time the side panel opens.

```xml
<drawing:ReflectionTextView MascotSource="mascot.svg" Text="My App" WaitsForIntro="True" TextSlideDistance="32" IntroLength="1800" />
```

## Agent UI (A2UI)

Two packages in this repo render [A2UI v1.0](https://a2ui.org) surfaces with native MAUI controls. They are a preview.

| Package | What it does |
| --- | --- |
| `CodeSoupCafe.A2UI.Core` | Protocol messages, surfaces, the data model, bindings, functions and actions. No UI framework. |
| `CodeSoupCafe.Maui.AgentUI` | `A2UISurfaceView`, an open component adapter registry, the basic catalog on stock MAUI controls, transports (JSONL replay, AG-UI). |

The catalog is open: an app registers its own controls as A2UI components. The library catalog adds the calendar, the vector canvas, SVG icons and toggle tabs. Hosts can save and restore a surface, get one commit per user edit, and show a surface read only.

## Infrastructure and drawing

| Folder | Namespace | Contents |
| --- | --- | --- |
| `Infrastructure/` | `CodeSoupCafe.Maui.Infrastructure.*` | Extensions, messaging, caching, in-app purchase models, converters, behaviors |
| `Drawing/` | `CodeSoupCafe.Maui.Drawing.*` | Touch pan, zoom and crosshair code; `BitmapInfo`, `Mandelbrot`; `ReflectionTextView` |

- The old slide-out more menu is in `archive/CodeSoupCafe.Maui/UI/MoreMenu/`. `ActionMenuOverlay` replaces it.
- The old `NavigationIcon`, `NavigationIconViewCell` and `ActionMenuItem` are in `archive/CodeSoupCafe.Maui/UI/NavigationIcon/`. `NavigationMenuItem` and `NavigationLink` replace them.
- `Infrastructure/Threading`, `Infrastructure/Registration`, `Infrastructure/Views/Validators` and `Infrastructure/Types/IARViewLauncher.cs` are not compiled.
- Errors go to the Splat logger (`LogHost.Default`).
