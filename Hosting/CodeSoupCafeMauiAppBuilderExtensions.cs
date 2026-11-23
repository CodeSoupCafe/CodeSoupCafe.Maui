namespace CodeSoupCafe.Maui.Hosting;

using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Handlers;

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

    // The calendar header pickers sit in themed chips, so they draw no native underline or border. The key is a name, not a property: it runs at handler connect.
    PickerHandler.Mapper.AppendToMapping(nameof(CalendarHeaderPicker), (handler, view) =>
    {
      if (view is not CalendarHeaderPicker)
      {
        return;
      }

#if ANDROID
      handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#elif IOS || MACCATALYST
      handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
#endif
    });

    return builder;
  }
}
