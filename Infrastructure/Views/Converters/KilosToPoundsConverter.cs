namespace CodeSoupCafe.Maui.Infrastructure.Views.Converters
{
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;
  using System;
  using System.Globalization;

  public class KilosToPoundsConverter : IValueConverter
  {
    private const double ImperialConversionPoundsToKilos = 0.453592;

    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
      if (double.TryParse(value?.ToString(), out var doubleValue))
        return doubleValue / ImperialConversionPoundsToKilos;

      return null;
    }

    public object? ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
      if (double.TryParse(value?.ToString(), out var doubleValue))
        return doubleValue * ImperialConversionPoundsToKilos;

      return null;
    }
  }
}