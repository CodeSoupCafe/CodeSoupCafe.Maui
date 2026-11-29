namespace CodeSoupCafe.Maui.Platforms.Android;

using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Graphics;
using CodeSoupCafe.Maui.Infrastructure.Resources;
using global::Android.Content;
using global::Android.Content.PM;
using global::Android.Graphics;
using global::Android.Graphics.Drawables;
using Microsoft.Extensions.Logging;
using MauiPlatform = Microsoft.Maui.ApplicationModel.Platform;

/// <summary>Android's own text actions for a selection: a row for each app that takes ACTION_PROCESS_TEXT, such as Translate or Search, then Share. A tap sends the selected text. On Android 11 and later the app manifest must query PROCESS_TEXT, or no apps show.</summary>
internal static class ProcessTextActions
{
  private const string PlainTextMimeType = "text/plain";
  private const string ProcessTextAutomationIdPrefix = "TextSelection.Menu.System.";
  private const string ShareAutomationId = "TextSelection.Menu.Share";

  public static IReadOnlyList<NavigationLink> For(TextSelection selection)
  {
    var packageManager = MauiPlatform.AppContext.PackageManager;
    if (packageManager is null)
    {
      return [];
    }

    var query = new Intent(Intent.ActionProcessText).SetType(PlainTextMimeType);
    var activities = OperatingSystem.IsAndroidVersionAtLeast(33)
      ? packageManager.QueryIntentActivities(query, PackageManager.ResolveInfoFlags.Of(0))
      : packageManager.QueryIntentActivities(query, (PackageInfoFlags)0);

    var rows = activities
      .Where(resolveInfo => resolveInfo.ActivityInfo is { Exported: true, PackageName: not null, Name: not null })
      .Select(resolveInfo => ProcessTextRow(resolveInfo, packageManager, selection))
      .OrderBy(row => row.Title, StringComparer.CurrentCultureIgnoreCase)
      .ToList();
    rows.Add(new NavigationLink(CscIcons.Share, GlobalStrings.TextSelectionShare, new Command(() => Share(selection.SelectedText)), selection, ShareAutomationId));
    return rows;
  }

  private static NavigationLink ProcessTextRow(ResolveInfo resolveInfo, PackageManager packageManager, TextSelection selection)
  {
    var activity = resolveInfo.ActivityInfo!;
    var icon = resolveInfo.LoadIcon(packageManager);
    return new NavigationLink
    {
      Title = resolveInfo.LoadLabel(packageManager),
      CreateIcon = icon is null ? null : () => IconView(icon),
      Command = new Command(() => ProcessText(activity.PackageName!, activity.Name!, selection.SelectedText)),
      CommandParameter = selection,
      AutomationId = ProcessTextAutomationIdPrefix + activity.Name,
    };
  }

  // The app's own icon, drawn once into a bitmap at row size.
  private static Image IconView(Drawable icon) => new()
  {
    Source = ImageSource.FromStream(() => ToPng(icon)),
    WidthRequest = NavigationMenuSizing.RowIconSize,
    HeightRequest = NavigationMenuSizing.RowIconSize,
    InputTransparent = true,
  };

  private static Stream ToPng(Drawable icon)
  {
    var density = MauiPlatform.AppContext.Resources?.DisplayMetrics?.Density ?? 1;
    var side = (int)Math.Ceiling(NavigationMenuSizing.RowIconSize * density);
    using var bitmap = Bitmap.CreateBitmap(side, side, Bitmap.Config.Argb8888!);
    using var canvas = new Canvas(bitmap);
    icon.SetBounds(0, 0, side, side);
    icon.Draw(canvas);
    var stream = new MemoryStream();
    bitmap.Compress(Bitmap.CompressFormat.Png!, 100, stream);
    stream.Position = 0;
    return stream;
  }

  private static void ProcessText(string packageName, string activityName, string text)
  {
    var intent = new Intent(Intent.ActionProcessText)
      .SetClassName(packageName, activityName)
      .SetType(PlainTextMimeType)
      .PutExtra(Intent.ExtraProcessText, text)
      .PutExtra(Intent.ExtraProcessTextReadonly, true);
    Start(intent);
  }

  private static void Share(string text)
  {
    var send = new Intent(Intent.ActionSend).SetType(PlainTextMimeType).PutExtra(Intent.ExtraText, text);
    Start(Intent.CreateChooser(send, (string?)null)!);
  }

  // The app can be gone, refuse the call, or the text can be too large for the intent; the tap then does nothing and the log says why.
  private static void Start(Intent intent)
  {
    if (MauiPlatform.CurrentActivity is not { } activity)
    {
      SelectableLabel.Logger?.LogWarning("ProcessTextActions: no activity is in front, so the text action did not start");
      return;
    }

    try
    {
      activity.StartActivity(intent);
    }
    catch (Java.Lang.RuntimeException exception)
    {
      SelectableLabel.Logger?.LogWarning(exception, "ProcessTextActions: the text action did not start");
    }
  }
}
