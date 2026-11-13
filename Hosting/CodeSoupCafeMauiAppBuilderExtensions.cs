namespace CodeSoupCafe.Maui.Hosting;

using CodeSoupCafe.Maui.Controls;

public static class CodeSoupCafeMauiAppBuilderExtensions
{
  /// <summary>Registers the library handlers. Call it in MauiProgram after UseMauiApp.</summary>
  public static MauiAppBuilder UseCodeSoupCafeMaui(this MauiAppBuilder builder)
  {
    builder.ConfigureMauiHandlers(handlers =>
    {
#if ANDROID
      handlers.AddHandler<TabSwipeHost, Platforms.Android.TabSwipeHostHandler>();
#endif
    });

    return builder;
  }
}
