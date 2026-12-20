<p align="center">
  <img src="assets/banner.svg" alt="CodeSoupCafe.Maui" width="720" />
</p>

<h3 align="center">Controls that ship in real .NET MAUI apps, plus a learning SDK for on-device agents.</h3>

<p align="center">
  <a href="https://www.nuget.org/packages/CodeSoupCafe.Maui"><img src="https://img.shields.io/nuget/v/CodeSoupCafe.Maui?label=NuGet&color=512BD4" alt="NuGet" /></a>
  <img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10" />
  <img src="https://img.shields.io/badge/platforms-Android%20%7C%20iOS%20%7C%20macOS%20%7C%20Windows-444" alt="Platforms" />
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-AAL-blue" alt="License: AAL" /></a>
</p>

<table>
  <tr>
    <td width="33%" align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="assets/media/sample-navigation-menu.webp" /><img src="assets/media/sample-navigation-menu-light.webp" alt="A navigation menu folds into a swipeable strip when a page opens" /></picture></td>
    <td width="33%" align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="assets/media/sample-vector-canvas.webp" /><img src="assets/media/sample-vector-canvas-light.webp" alt="A vector floor plan zooms to each room while two minimaps follow" /></picture></td>
    <td width="33%" align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="assets/media/sample-fast-scroll.webp" /><img src="assets/media/sample-fast-scroll-light.webp" alt="A fast scroll bar drags through hundreds of rows with a letter bubble" /></picture></td>
  </tr>
  <tr>
    <td align="center"><sub>The menu folds into a strip when a page opens. Swipe the strip for the next page.<br/><code>NavigationMenu</code> · <code>NavigationMenuStrip</code><br/>Video: <a href="assets/media/sample-navigation-menu-light.mp4">light</a> · <a href="assets/media/sample-navigation-menu.mp4">dark</a></sub></td>
    <td align="center"><sub>Zoom to a room, pan, and tap the minimap. The drawing stays sharp.<br/><code>VectorCanvasView</code> · <code>VectorMinimapView</code><br/>Video: <a href="assets/media/sample-vector-canvas-light.mp4">light</a> · <a href="assets/media/sample-vector-canvas.mp4">dark</a></sub></td>
    <td align="center"><sub>Drag from A to Z. Tiles draw when the list stops, and the next page loads at the end.<br/><code>FastScrollBar</code> · <code>ScrollSettleBehavior</code><br/>Video: <a href="assets/media/sample-fast-scroll-light.mp4">light</a> · <a href="assets/media/sample-fast-scroll.mp4">dark</a></sub></td>
  </tr>
</table>

## What's new

- **Learning SDK.** Store what the user says about your agent's work, and track each fix from proposal to undo. [See how it works](#learning-sdk).
- **Text pills.** Keys such as `@agent-id` or `#42` show as rounded pills that the user can tap. Android and iOS.
- **Count badges.** Set `BadgeCount` on a `ToggleIconButton` to show a count on its corner.
- **Card strip for agents.** An agent can show a sideways row of cards, and a tap on a card runs its action.

## Packages

| Package | What it does | Get it |
| --- | --- | --- |
| `CodeSoupCafe.Maui` | The MAUI controls and the theme | [NuGet](https://www.nuget.org/packages/CodeSoupCafe.Maui) |
| `CodeSoupCafe.Learning` | Feedback, cases and changes for on-device agents. Plain .NET, no UI. | [Source](Learning/CodeSoupCafe.Learning) |
| `CodeSoupCafe.A2UI.Core` | The A2UI protocol for .NET. Preview. | [Source](A2UI/CodeSoupCafe.A2UI.Core) |
| `CodeSoupCafe.Maui.AgentUI` | Draws A2UI surfaces with MAUI controls. Preview. | [Source](A2UI/CodeSoupCafe.Maui.AgentUI) |

## Why CodeSoupCafe.Maui

- **One look, light and dark.** Merge one theme. Change any color or style by its key.
- **Fast lists.** Tiles draw once. Paging waits until the list stops. A fast scroll bar jumps through thousands of rows.
- **Sharp at any zoom.** The vector canvas pinches, pans and hit-tests any SVG or MAUI drawing.
- **Adapts to the screen.** The menu changes between icons, rows and cards to fit phones, foldables, tablets and desktops.
- **Plain MAUI.** XAML or C#, MVVM friendly, no custom renderers to learn.

## Controls

Each control in light and in dark.

<table>
  <tr><td colspan="2"><b>Navigation menu</b><br/>One menu item in three sizes: compact, row and card. A list that picks its size from its width, a swipeable strip, and a menu that folds into a strip when the user opens a page. Pins included.<br/><sub><code>NavigationMenu</code> · <code>NavigationMenuList</code> · <code>NavigationMenuStrip</code> · <code>NavigationLink</code></sub></td></tr>
  <tr>
    <td width="50%"><img src="assets/screenshots/sample/navigation-menu-light.png" alt="Navigation menu, light" /></td>
    <td width="50%"><img src="assets/screenshots/sample/navigation-menu.png" alt="Navigation menu, dark" /></td>
  </tr>
  <tr><td colspan="2"><b>Popover menu</b><br/>One menu per page, next to a button or under the finger. It moves back to its anchor after a rotation, an unfold or a resize.<br/><sub><code>ActionMenuOverlay</code></sub></td></tr>
  <tr>
    <td width="50%"><img src="assets/screenshots/sample/popover-menu-light.png" alt="Popover menu, light" /></td>
    <td width="50%"><img src="assets/screenshots/sample/popover-menu.png" alt="Popover menu, dark" /></td>
  </tr>
  <tr><td colspan="2"><b>Vector canvas</b><br/>Any SVG or MAUI <code>IDrawable</code> with pinch, pan, tap zoom, tap select, overlays and a minimap. It stays sharp at every zoom.<br/><sub><code>VectorCanvasView</code> · <code>VectorMinimapView</code></sub></td></tr>
  <tr>
    <td width="50%"><img src="assets/screenshots/sample/vector-canvas-light.png" alt="Vector canvas, light" /></td>
    <td width="50%"><img src="assets/screenshots/sample/vector-canvas.png" alt="Vector canvas, dark" /></td>
  </tr>
  <tr><td colspan="2"><b>Lists that stay smooth</b><br/>A scroll settle gate for paging, a fast scroll bar with a letter bubble, and tiles that draw once.<br/><sub><code>ScrollSettleBehavior</code> · <code>FastScrollBar</code> · <code>SnapshotCanvasView</code> · <code>ObservableRangeCollection</code></sub></td></tr>
  <tr>
    <td width="50%"><img src="assets/screenshots/sample/lists-light.png" alt="Lists, light" /></td>
    <td width="50%"><img src="assets/screenshots/sample/lists.png" alt="Lists, dark" /></td>
  </tr>
  <tr><td colspan="2"><b>Calendar</b><br/>Month, week and day views with colored events. Tap events and days, and load events for the range on screen.<br/><sub><code>CalendarView</code></sub></td></tr>
  <tr>
    <td width="50%"><img src="assets/screenshots/sample/calendar-month-light.png" alt="Calendar, light" /></td>
    <td width="50%"><img src="assets/screenshots/sample/calendar-month.png" alt="Calendar, dark" /></td>
  </tr>
  <tr>
    <td width="50%"><img src="assets/screenshots/sample/calendar-week-light.png" alt="Calendar week, light" /></td>
    <td width="50%"><img src="assets/screenshots/sample/calendar-week.png" alt="Calendar week, dark" /></td>
  </tr>
  <tr><td colspan="2"><b>QR share kit</b><br/>Signed, compressed payloads in a branded QR code. A share popup and a camera scanner that checks the signature.<br/><sub><code>ShareQrPopup</code> · <code>QrScannerPage</code> · <code>SharePayloadCodec</code></sub></td></tr>
  <tr>
    <td width="50%"><img src="assets/screenshots/sample/qr-share-light.png" alt="QR share, light" /></td>
    <td width="50%"><img src="assets/screenshots/sample/qr-share.png" alt="QR share, dark" /></td>
  </tr>
  <tr><td colspan="2"><b>Icons, toggles and help</b><br/>SVG icons and buttons, segmented toggle cards, and a corner notch that explains a setting.<br/><sub><code>SvgIcon</code> · <code>SvgButton</code> · <code>CardToggleView</code> · <code>ToggleIconButton</code> · <code>InfoNotch</code> · <code>CountBadge</code></sub></td></tr>
  <tr>
    <td width="50%"><img src="assets/screenshots/sample/icons-and-buttons-light.png" alt="Icons and toggles, light" /></td>
    <td width="50%"><img src="assets/screenshots/sample/icons-and-buttons.png" alt="Icons and toggles, dark" /></td>
  </tr>
  <tr><td colspan="2"><b>Banner and popups</b><br/>A mascot and title with a glowing intro and a mirror reflection. A busy popup that runs your work.<br/><sub><code>ReflectionTextView</code> · <code>BusyPopup</code></sub></td></tr>
  <tr>
    <td width="50%"><img src="assets/screenshots/sample/reflection-banner-light.png" alt="Banner and popups, light" /></td>
    <td width="50%"><img src="assets/screenshots/sample/reflection-banner.png" alt="Banner and popups, dark" /></td>
  </tr>
</table>

**Text:** `MarkdownLabel` shows Markdown. `SelectableLabel` adds text selection, your own selection menu and text pills.

API and examples: **[docs/controls.md](docs/controls.md)**.

## Learning SDK

An agent gets an answer wrong, and the user tells you why. `CodeSoupCafe.Learning` keeps that feedback and the history of each fix on the device.

```mermaid
flowchart LR
  Note["Feedback note<br/>what the user said"] --> Case["Learning case<br/>what must run"]
  Case --> Change["Learning change<br/>old and new value"]
  Change --> Approved
  Change --> Rejected
  Approved --> Undone
```

| Store | What it keeps |
| --- | --- |
| `IFeedbackNoteRepository` | The user's own words about one piece of agent work, with an optional category from your list |
| `ILearningCaseRepository` | The question, and the tool or agent that must run for it. States: open, fixed, no change, passes now, could not repeat. |
| `ILearningChangeRepository` | One edit with its old value, new value, test result and approver. States: proposed, approved, rejected, undone. |
| `IDismissalRepository` | Subjects the user took off the list, as "won't fix" or "works now". The user can put them back. |

- **Your database.** The tables go in your app's SQLite file, through your own connection. An encrypted file works too.
- **No server.** The library makes no network calls.
- **No delete.** Undo, reject and restore are recorded as states, so the history stays.
- **Any agent.** You name the subjects, categories and change types. The library knows nothing about chat.

Your app finds the fix, tests it and applies it. The library stores each step.

### Set it up

The package is not on NuGet yet. Clone this repo and add a project reference:

```shell
dotnet add reference path/to/CodeSoupCafe.Maui/Learning/CodeSoupCafe.Learning/CodeSoupCafe.Learning.csproj
```

Your app also supplies the native SQLite library, such as a `SQLitePCLRaw` bundle. Give the SDK your open connection:

```csharp
using CodeSoupCafe.Learning;
using SQLite;

public sealed class AppConnectionProvider(SQLiteAsyncConnection connection) : ISqliteConnectionProvider
{
  public Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken = default) =>
    Task.FromResult(connection);
}
```

```csharp
// MauiProgram.cs, after you register your SQLiteAsyncConnection
builder.Services.AddSingleton<ISqliteConnectionProvider, AppConnectionProvider>();
builder.Services.AddSingleton<IFeedbackNoteRepository, SqliteFeedbackNoteRepository>();
builder.Services.AddSingleton<ILearningCaseRepository, SqliteLearningCaseRepository>();
builder.Services.AddSingleton<ILearningChangeRepository, SqliteLearningChangeRepository>();
builder.Services.AddSingleton<IDismissalRepository, SqliteDismissalRepository>();
```

### Follow one fix

```csharp
// The user reports a wrong answer.
await notes.SaveAsync(answerId, "It did not look at my calendar.");
await cases.SaveAsync(answerId, "What do I have today?", ExpectedTargetType.Tool, "calendar_search");

// Your app proposes a change. MyChangeType is your own enum.
var change = await changes.AddAsync(
  answerId, (int)MyChangeType.ToolDescription, "calendar_search", oldText, newText, testResult);

// The user approves it, and your app applies it.
await changes.ApproveAsync(change.Id, ChangeApprover.User);
await cases.SetStateAsync(answerId, LearningCaseState.Fixed);

// To undo, your app puts change.OldValue back and records it.
await changes.SetStateAsync(change.Id, LearningChangeState.Undone);
```

## Quick start for the controls

```shell
dotnet add package CodeSoupCafe.Maui
```

```csharp
// MauiProgram.cs
using CodeSoupCafe.Maui.Hosting;
using CommunityToolkit.Maui;
using SkiaSharp.Views.Maui.Controls.Hosting;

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
<controls:NavigationMenu
    xmlns:controls="clr-namespace:CodeSoupCafe.Maui.Controls;assembly=CodeSoupCafe.Maui"
    Items="{Binding MenuItems}"
    SelectedItem="{Binding Selected, Mode=TwoWay}" />
```

## Try the showcase

The [showcase sample](samples/AgentUI.Sample) opens on a small home planner built from these controls:

- **Rooms.** Tap a room on the floor plan to see its tasks.
- **Tasks.** Add, finish, share or archive a task. The planner saves it in SQLite on the device.
- **Dates.** See open tasks on the calendar in the color of their room.
- **Share.** Show a task as a QR code, and scan it on a second device.

<table>
  <tr>
    <td width="33%" align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="assets/screenshots/sample/planner-home.png" /><img src="assets/screenshots/sample/planner-home-light.png" alt="The home planner's first screen" /></picture><br/><sub>Home</sub></td>
    <td width="33%" align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="assets/screenshots/sample/planner-rooms.png" /><img src="assets/screenshots/sample/planner-rooms-light.png" alt="A floor plan with a task count in each room" /></picture><br/><sub>Rooms</sub></td>
    <td width="33%" align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="assets/screenshots/sample/planner-tasks.png" /><img src="assets/screenshots/sample/planner-tasks-light.png" alt="A list of home care tasks" /></picture><br/><sub>Tasks</sub></td>
  </tr>
  <tr>
    <td width="33%" align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="assets/screenshots/sample/planner-task-menu.png" /><img src="assets/screenshots/sample/planner-task-menu-light.png" alt="A menu to finish, share or archive a task" /></picture><br/><sub>Task menu</sub></td>
    <td width="33%" align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="assets/screenshots/sample/planner-dates.png" /><img src="assets/screenshots/sample/planner-dates-light.png" alt="Open tasks on a month calendar" /></picture><br/><sub>Dates</sub></td>
    <td width="33%" align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="assets/screenshots/sample/planner-share.png" /><img src="assets/screenshots/sample/planner-share-light.png" alt="A task as a QR code" /></picture><br/><sub>Share</sub></td>
  </tr>
</table>

A switch on the first screen shows the app in light or dark. The side menu has a page for each control group and for the agent UI. The sample needs no server, no keys and no network.

```shell
dotnet build samples/AgentUI.Sample -t:Run -f net10.0-android
```

## Agent UI preview

`CodeSoupCafe.A2UI.Core` and `CodeSoupCafe.Maui.AgentUI` draw [A2UI](https://a2ui.org) agent surfaces with native MAUI controls. The catalog includes the calendar, vector canvas, tables, steppers, chips and the card strip. You can register your own controls as agent components. See [docs/controls.md](docs/controls.md#agent-ui-a2ui).

## Requirements

- .NET 10. The controls also need the MAUI workload.
- Controls: Android 5.0 (API 21), iOS 14.2, Mac Catalyst 14, Windows 10 (19041) or later
- Controls use ReactiveUI, SkiaSharp, Svg.Skia and CommunityToolkit.Maui. The Learning SDK uses sqlite-net.

## Contribute

```shell
dotnet test tests/CodeSoupCafe.Maui.Tests
dotnet test tests/CodeSoupCafe.Learning.Tests
```

Both run with no device.

## License

Version 3.0.0 and later use the [Attribution Assurance License](LICENSE) (SPDX `AAL`). Version 2.x and earlier stay under the MIT license.

The AAL requires visible credit to the original developer. Each time an app that uses this library starts, it must show this credit in a prominent place, such as a splash screen, an About banner, or a startup banner:

> Uses CodeSoupCafe.Maui controls by CodeSoupCafe, LLC — https://github.com/codesoupcafe/CodeSoupCafe.Maui

Apps must also include the [LICENSE](LICENSE) text in their documentation.
