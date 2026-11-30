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
#elif IOS
      // A UILabel cannot select text, so a SelectableLabel and every label built on it get a text view.
      handlers.AddHandler<SelectableLabel, Platforms.iOS.SelectableLabelHandler>();
#endif
    });

    // Only a SelectableLabel takes these mappings, so every app gets them.
#if ANDROID
    Platforms.Android.SelectableLabelMapping.Register();
#elif WINDOWS
    Platforms.Windows.SelectableLabelMapping.Register();
#elif IOS
    Platforms.iOS.SelectableLabelMapping.Register();
#endif

#if IOS
    // Every keyboard on iPhone can be hidden: a hide bar above it, and a drag down in any list.
    Platforms.iOS.KeyboardDismissMapping.Register();
#endif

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

  /// <summary>Opt in: on Android, a CollectionView holds its position while the user selects text in a row. It replaces the handler of every CollectionView.</summary>
  public static MauiAppBuilder UseSelectableTextLists(this MauiAppBuilder builder)
  {
#if ANDROID
    builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<CollectionView, Platforms.Android.SelectableTextCollectionViewHandler>());
#endif
    return builder;
  }
}
