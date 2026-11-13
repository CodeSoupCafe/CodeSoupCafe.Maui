using System;
using TimeZoneConverter;

namespace CodeSoupCafe.Maui.Infrastructure.Extensions
{
  public static class DateTimeExtensions
  {
    public static DateTime AsLocalTime(this DateTime dateTime, string timeZoneString)
    {
      try
      {
        var cstZone = TZConvert.GetTimeZoneInfo(timeZoneString);
        return TimeZoneInfo.ConvertTimeFromUtc(dateTime.ToUniversalTime(), cstZone);
      }
      catch
      {
        return dateTime;
      }
    }

    public static DateTime AsLocalTime(this DateTimeOffset dateTime, string timeZoneString)
    {
      try
      {
        var cstZone = TZConvert.GetTimeZoneInfo(timeZoneString);
        return TimeZoneInfo.ConvertTimeFromUtc(dateTime.UtcDateTime, cstZone);
      }
      catch
      {
        return dateTime.UtcDateTime;
      }
    }
  }
}