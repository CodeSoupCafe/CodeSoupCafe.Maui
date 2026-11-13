namespace CodeSoupCafe.Maui.Infrastructure.Views.Converters
{
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;
  using System;
  using System.Globalization;

  public class CentimetersToFeetConverter : IValueConverter
  {
    private const double ImperialConversionInchesToCentimeters = 2.54;

    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
      if (double.TryParse(value?.ToString(), out var doubleValue))
        return Math.Floor(System.Convert.ToDecimal(doubleValue / ImperialConversionInchesToCentimeters / 12));

      return null;
    }

    public object? ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
      if (decimal.TryParse(value?.ToString(), out var decimalValue))
        return System.Convert.ToDouble(decimalValue * 12 * System.Convert.ToDecimal(ImperialConversionInchesToCentimeters));

      return null;
    }
  }
}