namespace CodeSoupCafe.Maui.Infrastructure.InAppPurchasing.Converters
{
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;
  using System;
  using System.Globalization;

  public class SubscriptionConverter : IValueConverter
  {
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
      if (Device.RuntimePlatform == Device.Android)
        if (value is string subscriptionAbbreviation &&
          subscriptionAbbreviation.ToCharArray() is char[] characters &&
          characters.Length >= 3)
          return $"{ToNumber(characters[1])}{ToTimePeriod(characters[2])}";

      if (Device.RuntimePlatform == Device.iOS)
        return AppleEraseDay((string)value);

      return value;
    }

    private string AppleEraseDay(string period) => period switch
    {
      "Day" => string.Empty,
      _ => period
    };

    private object ToTimePeriod(char v) => v switch
    {
      'Y' => "Year",
      'M' => "Month",
      'W' => "Week",
      'D' => "Day",
      _ => v
    };

    private string ToNumber(char v)
    {
      return v == '1' ? string.Empty : $"{v} ";
    }

    public object? ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
      if (value is string expandedValue)
        return expandedValue; // TODO: regex to collapse? or better impl above and here.

      return null;
    }

  }
}