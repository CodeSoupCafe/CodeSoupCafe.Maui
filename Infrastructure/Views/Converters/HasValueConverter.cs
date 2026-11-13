namespace CodeSoupCafe.Maui.Infrastructure.Views.Converters
{
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;
  using System;
  using System.Globalization;

  public class HasValueConverter : IValueConverter
  {
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
      var isNotValue = parameter is bool paramBoolean && paramBoolean;

      if (value is null)
        return isNotValue;

      if (value is string stringValue)
        return isNotValue ? string.IsNullOrWhiteSpace(stringValue) : !string.IsNullOrWhiteSpace(stringValue);

      if (value is int intValue)
        return isNotValue ? intValue == 0 : intValue > 0;

      return !isNotValue;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
      return value;
    }
  }
}