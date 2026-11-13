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

### 5. Border vs Frame Quick Reference

| Frame Property | Border Equivalent                          |
| -------------- | ------------------------------------------ |
| `CornerRadius` | `Border.StrokeShape` with `RoundRectangle` |
| `BorderColor`  | `Border.Stroke`                            |
| `HasShadow`    | `Border.Shadow`                            |
| `Padding`      | `Border.Padding` (same)                    |
