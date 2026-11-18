# CodeSoupCafe.Maui

![CodeSoupCafe, LLC console banner](assets/banner.svg)

Reusable .NET MAUI controls for SurfaceBurnCalc and free-friend.

| Part | Type | What it does |
|---|---|---|
| Menu item | `Controls.NavigationMenuItem`, `NavigationLink` | The one menu item: a card with an icon and a title in three sizes (Compact, Row, Card). |
| Menu list | `Controls.NavigationMenuList` | Vertical list of menu items. In Auto mode it picks the size from its own width. |
| Menu strip | `Controls.NavigationMenuStrip`, `TabSwipeHost` | Horizontal scrolling menu items with chevrons and a selected item. A swipe on the content moves to the neighbor. |
| Menu switch | `Controls.NavigationMenu` | Header and list until a link with content is picked, then a strip at the top with that content under it. |
| Popover menu | `Controls.ActionMenuOverlay` | One menu per page. Its rows are menu items in Row size. It moves back to its anchor after a rotation or a resize. |
| SVG icon | `Controls.SvgIcon`, `Controls.SvgButton` | Draws an app-package SVG. Each SVG is parsed once, keyed by a hash of its bytes. |
| Card toggle | `Controls.CardToggleView`, `Controls.ToggleIconButton` | On/off icon buttons in one card, with a divider between each pair. On shows full; off shows faded. One button makes a framed on/off button. |
| Snapshot canvas | `Controls.SnapshotCanvasView` | Draws a tile once and keeps the image. It does not draw while its list moves. |
| Scroll settle gate | `Behaviors.ScrollSettleBehavior` | Tells when a list moves and settles. Runs the paging commands at a settle near an edge. |
| Range collection | `Collections.ObservableRangeCollection<T>` | Sends row notices, not `Reset`, so a CollectionView keeps its rows. |

Packages: ReactiveUI 26.0.1, SkiaSharp 3.116.1, Svg.Skia 4.8.0. Svg.Skia 4.9 and later need SkiaSharp 3.119.2.

## Setup

Merge the theme in `App.xaml`. The controls read their colors and styles with `DynamicResource`.

    <Application.Resources>
      <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
          <styles:CodeSoupCafeTheme xmlns:styles="clr-namespace:CodeSoupCafe.Maui.Resources.Styles;assembly=CodeSoupCafe.Maui" />
        </ResourceDictionary.MergedDictionaries>
      </ResourceDictionary>
    </Application.Resources>

To change a color or a style, define the same key in your app resources. The keys are:

- Colors: `CscMenuSurfaceLight`, `CscMenuSurfaceDark`, `CscMenuTextLight`, `CscMenuTextDark`, `CscIconTintLight`, `CscIconTintDark`, `CscMenuStripSurfaceLight`, `CscMenuStripSurfaceDark` (behind the strip chevrons)
- Brushes: `CscMenuStrokeLight`, `CscMenuStrokeDark`, `CscMenuShadow`
- Styles: `CscActionMenuStyle` (Border), `CscActionMenuLabelStyle` (Label), `CscIconButtonStyle` (SvgButton), `CscIconStyle` (SvgIcon)
- Menu item: `CscMenuItemStyle`, `CscMenuItemSelectedStyle` (NavigationMenuItem), `CscMenuItemTitleStyle`, `CscMenuItemCaptionStyle`, `CscMenuStripChevronStyle` (Label)
- Card toggle: `CscToggleCardStyle` (CardToggleView), `CscToggleDividerStyle` (BoxView), `CscToggleButtonOnStyle`, `CscToggleButtonOffStyle` (ToggleIconButton)

The styles use the color keys as static resources. To change only a color, override the style that uses it.

SkiaSharp needs `.UseSkiaSharp()` in `MauiProgram`. The library handlers need `.UseCodeSoupCafeMaui()` (namespace `CodeSoupCafe.Maui.Hosting`).

## Menu items

`NavigationLink` is the one model: `Title`, `Icon` (a font glyph) or `IconSource` (a `CscIcons` constant or an app SVG), `IconStyle`, `Command`, `CommandParameter`, `AutomationId`, `IsSelected`. A glyph is drawn with the app Label style named by `IconStyle`, for example `NormalIcon`.

    var items = new ObservableCollection<NavigationLink>
    {
      new(CscIcons.Share, "Share", ShareCommand),
      new() { Icon = IconStrings.Settings, IconStyle = LinkIconStyle.NavigationIcon, Title = "Preferences", Command = OpenPreferences },
    };

A vertical list. `SizeMode="Auto"` measures its own width: under `CompactMaxWidth` (96) the items are Compact, from `CardMinWidth` (360) up they wrap as Cards, between they are Rows. Cards fill each row: two per row until four fit, then as many as fit at 180. `ContentPadding` (on `NavigationMenu`, `ListPadding`) keeps the items off the edge; the header keeps the full width. `SelectionMode="None"` leaves `Link.IsSelected` to the app, as a tool bar needs.

    <controls:NavigationMenuList Items="{Binding Tools}" SizeMode="Compact" SelectionMode="None" ShowTitles="{Binding ShowIconLabels}" />

A horizontal strip with chevrons. The tapped item is selected and scrolled into view. Put the page content in a `TabSwipeHost` whose swipe commands call `SelectNext` and `SelectPrevious`.

    <controls:NavigationMenuStrip Items="{Binding Tabs}" SelectedItem="{Binding SelectedTab, Mode=TwoWay}" />

The switch shows `Header` and the list. A link with `CreateContent` set is a page: a tap collapses the menu to the strip and shows that view under it. A swipe on the content moves to the neighbor link with content. A second tap on the selected link, `ExpandCommand`, or `SelectedItem = null` shows the list again. A link without `CreateContent` only runs its command. `IsCollapsed` is read only. `CardMinWidth` and `CompactMaxWidth` go to the list, for a narrow side panel that should still show cards.

    <controls:NavigationMenu Items="{Binding MenuItems}" SelectedItem="{Binding Selected, Mode=TwoWay}" CardMinWidth="280">
      <controls:NavigationMenu.Header>
        <drawing:ReflectionTextView Text="My App" />
      </controls:NavigationMenu.Header>
    </controls:NavigationMenu>

The move. On a tap, the header slides up and away with the list while the items fly into the strip. The content is built after the items land, and it rises into place as it fades in. Back does the reverse. In a drawer, such as a Shell flyout, a sideways drag on the strip or the content scrolls or swipes, and the drawer stays open. A drag on the list still closes the drawer.

Narrow screens. Set `ShowsContentInPlace="False"` to keep the list on a tap on a link with content. The menu then raises `ContentRequested` with the link, and the app shows the content somewhere else, such as on a page. A change to false shows the list again. On that page, a second `NavigationMenu` can show the strip and the content. Set its `BackCommand` to leave the page: the back arrow runs it, and a second tap on the selected item does nothing.

    <controls:NavigationMenu ShowsContentInPlace="{Binding IsWide}" ContentRequested="OnContentRequested" />
    <controls:NavigationMenu Items="{Binding Tabs}" BackLink="{Binding Back}" BackCommand="{Binding LeavePageCommand}" />

Pins. Set `CanPin="True"` to show a pin on Row and Card items. Compact items and the strip show no pin. The pin is faded on an unpinned link and solid on a pinned link. A tap on the pin runs `PinCommand` with the link, and the item tap does not run. The app sets `IsPinned` and `PinOrder` and stores them. The list and the strip then show pinned links first, by `PinOrder`, then the other links in source order (`NavigationMenuOrder.Arrange`). A swipe follows the same order.

    <controls:NavigationMenu Items="{Binding MenuItems}" CanPin="True" PinCommand="{Binding TogglePinCommand}" />

Banner. `ReflectionTextView` draws an optional mascot (`MascotSource`) and a title on a surface line, with a blurred mirror under both. `PlayIntro()` fades the mascot and the text in with a white glow. The text slides gently from left to right as it fades in, and its glow and reflection move with it. Then the reflection shows from the surface line down. `TextSlideDistance` sets how far left the text starts, in device-independent units (default 24, 0 keeps it still). `IntroLength` sets the intro length in milliseconds (default 1600). `WaitsForIntro="True"` keeps the view empty until `PlayIntro` runs. Call `PlayIntro` the first time the side panel opens.

    <drawing:ReflectionTextView MascotSource="mascot.svg" Text="My App" WaitsForIntro="True" TextSlideDistance="32" IntroLength="1800" />

## Popover menu

Put the overlay last in the page root grid, spanning every row.

    <Grid RowDefinitions="Auto,*">
      ...
      <controls:ActionMenuOverlay x:Name="actionMenu" Grid.RowSpan="2" />
    </Grid>

Open it from a button, a tap, or a point inside the anchor. The rows are `NavigationLink` items:

    actionMenu.Open(moreButton, items, context: moreButton);
    actionMenu.Open(tappedEventArgs, rowView, items, context: message);
    actionMenu.Open(pointInAnchor, editor, items, context: message);

The menu closes on a tap or drag outside it, and when the page disappears. After a rotation, an unfold, or a window resize it moves back to its anchor. If the anchor is a recycled list cell that now shows another row, the menu closes.

`ItemGalleryView` uses the same overlay. Give it the rows and the SVG for its "more" button. Each row's command gets the tapped item as its parameter. The page must have an overlay.

    <controls:ItemGalleryView ItemContextCommands="{Binding ItemMenuRows}"
                              MoreIconSource="more_options_icon.svg" />

## SVG icon

    <controls:SvgButton Source="add_round_icon.svg"
                        Command="{Binding AddCommand}"
                        Style="{DynamicResource CscIconButtonStyle}" />

The SVG file must be in the app package (`MauiAsset`).

## Scroll settle gate and paging

Attach the behavior to a CollectionView. Remove `RemainingItemsThreshold`; the settle check replaces it.

    <CollectionView ItemsSource="{Binding Recordings}">
      <CollectionView.Behaviors>
        <behaviors:ScrollSettleBehavior x:Name="listSettle"
                                        EdgeThreshold="5"
                                        LoadNewerCommand="{Binding LoadNewerCommand}"
                                        LoadOlderCommand="{Binding LoadOlderCommand}" />
      </CollectionView.Behaviors>
    </CollectionView>

- `IsMoving` is true from the first `Scrolled` event of a gesture until the list settles. Do not change the list and do not start heavy work while it is true.
- At a settle, `LoadNewerCommand` runs once when the first visible index is `EdgeThreshold` or less. `LoadOlderCommand` runs once when the last visible index is within `EdgeThreshold` of the end.
- `SettledRange` is the visible range at the last settle. Load per-row data for that range only.
- `Phases` sends `ScrollPhase.Moving` and `ScrollPhase.Settled` once per gesture.
- The offset poll stops at the settle. Nothing runs while the list is idle.

## Snapshot canvas

Subclass it and draw in `DrawContent`. It runs once per snapshot.

    public sealed class ChartTile : SnapshotCanvasView
    {
      protected override bool DrawContent(SKCanvas canvas, SKImageInfo info) { ... }
    }

- Return false from `DrawContent` when the data is not ready. Then no snapshot is kept, and the next paint draws again.
- `EncodeSnapshot()` gives the last snapshot as PNG data, for example to share it.
- A recreated surface of the same size draws the snapshot again, with no new draw.
- A new `BindingContext` or `InvalidateContent()` drops the snapshot of this view only.
- Inside a list with a `ScrollSettleBehavior`, the tile waits for the settle before it draws.
- The snapshot is freed on unbind, when the handler is removed, and in `Dispose`.

## Infrastructure and Drawing

These folders came from SurfaceBurnCalc (`CodeSoupCafe.Infrastructure` and `CodeSoupCafe.Xamarin.Drawing`) on 2026-11-12.

| Folder | Namespace | Contents |
| --- | --- | --- |
| `Infrastructure/` | `CodeSoupCafe.Maui.Infrastructure.*` | Extensions, messaging, caching, in-app purchase models, converters, behaviors |
| `Drawing/` | `CodeSoupCafe.Maui.Drawing.*` | Touch pan, zoom, and crosshair code; `BitmapInfo`, `Mandelbrot` |

- The old slide-out more menu is in `archive/CodeSoupCafe.Maui/UI/MoreMenu/`. `ActionMenuOverlay` replaces it.
- The old `NavigationIcon`, `NavigationIconViewCell`, and `ActionMenuItem` are in `archive/CodeSoupCafe.Maui/UI/NavigationIcon/`. `NavigationMenuItem` and `NavigationLink` replace them (spec 008).

- `Infrastructure/Threading`, `Infrastructure/Registration`, `Infrastructure/Views/Validators`, and `Infrastructure/Types/IARViewLauncher.cs` are not compiled, as before.
- Errors go to the Splat logger (`LogHost.Default`). AppCenter is gone.

## Tests

    dotnet test tests/CodeSoupCafe.Maui.Tests --filter "FullyQualifiedName~CodeSoupCafe.Maui.Tests"

The library has a plain `net10.0` target for these tests. It has no platform code.

## License

- Version 3.0.0 and later use the [Attribution Assurance License](LICENSE) (SPDX `AAL`).
- Version 2.x and earlier stay under the MIT license.

The AAL requires visible credit. Each time an app that uses this library starts, it must show this information in a prominent place, such as a splash screen or banner:

- Name: CodeSoupCafe, LLC
- Professional identification: Developer of CodeSoupCafe.Maui controls
- URL: https://github.com/codesoupcafe/CodeSoupCafe.Maui

Apps must also include the [LICENSE](LICENSE) text in their documentation.
