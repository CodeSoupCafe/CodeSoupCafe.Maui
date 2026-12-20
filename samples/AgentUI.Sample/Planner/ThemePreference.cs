namespace AgentUI.Sample.Planner;

/// <summary>The user's choice of light, dark or the system theme. It is saved, and it never changes the phone's own setting.</summary>
public static class ThemePreference
{
  private const string StorageKey = "planner-app-theme";

  public static AppTheme Saved => (AppTheme)Preferences.Default.Get(StorageKey, (int)AppTheme.Unspecified);

  public static void Choose(Application application, AppTheme theme)
  {
    ArgumentNullException.ThrowIfNull(application);
    Preferences.Default.Set(StorageKey, (int)theme);
    application.UserAppTheme = theme;
  }

  public static void Restore(Application application)
  {
    ArgumentNullException.ThrowIfNull(application);
    application.UserAppTheme = Saved;
  }

  /// <summary>Runs the action with true for dark when the view loads and on each theme change while it is loaded.</summary>
  public static void Follow(VisualElement view, Action<bool> apply)
  {
    ArgumentNullException.ThrowIfNull(view);
    ArgumentNullException.ThrowIfNull(apply);
    // The application resolves "system" to light or dark; the event can carry the unresolved choice.
    void OnThemeChanged(object? sender, AppThemeChangedEventArgs e) => apply(Application.Current?.RequestedTheme == AppTheme.Dark);
    view.Loaded += (_, _) =>
    {
      if (Application.Current is { } application)
      {
        application.RequestedThemeChanged -= OnThemeChanged;
        application.RequestedThemeChanged += OnThemeChanged;
        apply(application.RequestedTheme == AppTheme.Dark);
      }
    };
    view.Unloaded += (_, _) =>
    {
      if (Application.Current is { } application)
      {
        application.RequestedThemeChanged -= OnThemeChanged;
      }
    };
  }
}
