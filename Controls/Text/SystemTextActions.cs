namespace CodeSoupCafe.Maui.Controls;

/// <summary>The system text actions an overlay selection menu shows under the app rows. Android lists its process-text apps and Share; iOS shows them in its native menu, and Windows has none.</summary>
internal static class SystemTextActions
{
  public static IReadOnlyList<NavigationLink> For(TextSelection selection) =>
#if ANDROID
    Platforms.Android.ProcessTextActions.For(selection);
#else
    [];
#endif
}
