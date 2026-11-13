namespace CodeSoupCafe.Maui.Infrastructure.Views.Converters
{
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;
  using System;
  using System.Globalization;
  using System.Text.RegularExpressions;

  public class RegexMatchConverter : IValueConverter
  {
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
      if (!(value is string inputString) ||
        !(parameter is string regexExpressionString))
        return value;

      var regularExpression = new Regex(regexExpressionString);
      var matchResults = regularExpression.Matches(inputString);

      var result = matchResults[matchResults.Count - 1];

      return string.IsNullOrWhiteSpace(result.Value) ? value : result.Value;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
      return value;
    }
  }
}