namespace CodeSoupCafe.Maui.Infrastructure.Views.Converters
{
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;
  using System;
  using System.Globalization;

  public class ReverseBoolValueConverter : IValueConverter
  {
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
      if (!(value is bool)) return false;
      return !(bool)value;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
      if (!(value is bool)) return false;
      return !(bool)value;
    }
  }
}