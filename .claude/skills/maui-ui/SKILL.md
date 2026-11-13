---
name: maui-ui-rules-and-preferences
description: This skill provides guidance for writing XAML, creating UI components, working with preferences/settings, or managing reactive subscriptions lifecycle in .NET MAUI applications.
---

## Steps

### 1. Never Use Frame

**Do not use Frame in any XAML or C# UI code. Always use Border.**

- Use `Border.StrokeShape` for border color and corner radius
- Use the `Shadow` property for drop shadows
- Remove all Frame-specific properties

**Sample:**

```xaml
<Border Padding="12"
        BackgroundColor="White"
        Shadow="4,4,8,Black">
    <Border.StrokeShape>
        <RoundRectangle Stroke="Gray" CornerRadius="8"/>
    </Border.StrokeShape>
    <!-- Content here -->
</Border>
```

### 2. Reactive State & Preferences

| Guideline                          | Details                                                                                                                               |
| ---------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------- |
| **Centralize preferences**         | Share one set of keys and defaults across ViewModels, services, and storage to avoid drift                                            |
| **Lifecycle-aware subscriptions**  | Use disposables that can be reactivated (e.g., `SerialDisposable` + `OnAppearing`/`OnDisappearing`) instead of one-shot subscriptions |
| **Register concrete instances**    | Register alongside abstractions in DI when runtime updates are needed                                                                 |
| **Apply settings at runtime**      | Apply to long-lived components; avoid duplicated hard-coded defaults                                                                  |
| **Prefer ReactiveObject patterns** | Use `ReactiveObject`/`ReactiveCommand` over ad-hoc event handlers                                                                     |

### 3. Subscription Lifecycle Pattern

```csharp
public partial class MyPage : ContentPage
{
    private readonly SerialDisposable subscriptions = new();

    protected override void OnAppearing()
    {
        base.OnAppearing();

        var disposables = new CompositeDisposable();

        // Set up subscriptions
        ViewModel.SomeObservable
            .Subscribe(value => { /* handle */ })
            .DisposeWith(disposables);

        subscriptions.Disposable = disposables;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        subscriptions.Disposable = Disposable.Empty;
    }
}
```

### 4. Preferences Facade Pattern

```csharp
public interface IAppPreferences
{
    string LastDeviceId { get; set; }
    bool DarkModeEnabled { get; set; }
}

public class AppPreferences : IAppPreferences
{
    private const string LastDeviceIdKey = "last_device_id";
    private const string DarkModeKey = "dark_mode";

    public string LastDeviceId
    {
        get => Preferences.Get(LastDeviceIdKey, string.Empty);
        set => Preferences.Set(LastDeviceIdKey, value);
    }

    public bool DarkModeEnabled
    {
        get => Preferences.Get(DarkModeKey, false);
        set => Preferences.Set(DarkModeKey, value);
    }
}
```

### 5. Popup v2 Pattern (CommunityToolkit.Maui 13+)

**Always use the Popup v2 API. Never use the legacy Popup API.**

| Rule | Details |
| --- | --- |
| **Typed popups** | Extend `Popup<TResult>` when returning a value, not `Popup` |
| **XAML TypeArguments** | Add `x:TypeArguments` on the `toolkit:Popup` root element |
| **Close from popup** | Call `await CloseAsync(result)` on the popup itself |
| **Never use Shell to close** | Do NOT use `Shell.Current.ClosePopupAsync(result)` |
| **Show from page** | Call `this.ShowPopupAsync<TResult>(popup, PopupOptions.Empty, CancellationToken.None)` |
| **Never use Shell to show** | Do NOT use `Shell.Current.ShowPopupAsync<T>(popup)` |
| **Check dismissal** | Always check `popupResult.WasDismissedByTappingOutsideOfPopup` before reading `.Result` |

**XAML sample (typed popup):**

```xaml
<toolkit:Popup xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
               xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
               xmlns:toolkit="http://schemas.microsoft.com/dotnet/2022/maui/toolkit"
               xmlns:pages="clr-namespace:app.Pages"
               x:TypeArguments="pages:MyResult"
               x:Class="app.Pages.MyPopup">
    <!-- Content here -->
</toolkit:Popup>
```

**Code-behind sample:**

```csharp
public partial class MyPopup : Popup<MyResult>
{
    public MyPopup()
    {
        InitializeComponent();
    }

    private async void OnItemSelected(object? sender, EventArgs e)
    {
        await CloseAsync(new MyResult { /* ... */ });
    }
}
```

**Caller sample:**

```csharp
var popup = new MyPopup();
var popupResult = await this.ShowPopupAsync<MyResult>(
    popup, PopupOptions.Empty, CancellationToken.None);

if (popupResult.WasDismissedByTappingOutsideOfPopup)
{
    return;
}

if (popupResult.Result is { } result)
{
    // Handle result
}
```

### 6. Border vs Frame Quick Reference

| Frame Property | Border Equivalent                          |
| -------------- | ------------------------------------------ |
| `CornerRadius` | `Border.StrokeShape` with `RoundRectangle` |
| `BorderColor`  | `Border.Stroke`                            |
| `HasShadow`    | `Border.Shadow`                            |
| `Padding`      | `Border.Padding` (same)                    |
