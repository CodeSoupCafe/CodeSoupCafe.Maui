using System;

namespace CodeSoupCafe.Maui.Infrastructure
{
  public static class Constants
  {
    // TEMP TODO: Change to user config setting
    public const string TimeZone = "US/Eastern";

    // Literals

    // UI Related
    public static TimeSpan BroadcastHideMenuDelayInMilliseconds = TimeSpan.FromMilliseconds(33);

    public static TimeSpan BroadcastMinimumDelayInMilliseconds = TimeSpan.FromMilliseconds(109);

    // Gateway timing
    public const int HttpTimeoutMilliseconds = 10000;

    public const int DefaultIsOlderThanDays = 3;
    public const double HoursToCacheAuthStatus = 1;
    public const double DaysToCacheIapPurchases = 14;
    public const double DaysToCacheIapPurchaseItems = 1;
  }
}