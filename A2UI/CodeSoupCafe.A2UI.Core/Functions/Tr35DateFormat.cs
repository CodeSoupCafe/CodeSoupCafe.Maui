namespace CodeSoupCafe.A2UI.Core.Functions;

using System.Globalization;
using System.Text;

/// <summary>Writes a date with a Unicode TR35 pattern, field by field. A pattern letter it does not know fails with EXPRESSION_ERROR.</summary>
public static class Tr35DateFormat
{
  public static string Format(DateTime moment, string pattern, CultureInfo culture)
  {
    var names = culture.DateTimeFormat;
    var output = new StringBuilder(pattern.Length * 2);
    var position = 0;
    while (position < pattern.Length)
    {
      var letter = pattern[position];
      if (letter == '\'')
      {
        position = AppendQuoted(pattern, position, output);
        continue;
      }

      if (!char.IsAsciiLetter(letter))
      {
        output.Append(letter);
        position++;
        continue;
      }

      var count = 1;
      while (position + count < pattern.Length && pattern[position + count] == letter)
      {
        count++;
      }

      output.Append(Field(moment, letter, count, names, culture));
      position += count;
    }

    return output.ToString();
  }

  private static string Field(DateTime moment, char letter, int count, DateTimeFormatInfo names, CultureInfo culture) =>
    letter switch
    {
      'y' => Year(moment.Year, count),
      'Y' => Year(ISOWeek.GetYear(moment), count),
      'M' or 'L' => Month(moment.Month, count, names),
      'd' => Number(moment.Day, count),
      'D' => Number(moment.DayOfYear, count),
      'E' => count <= 3 ? names.GetAbbreviatedDayName(moment.DayOfWeek) : count == 4 ? names.GetDayName(moment.DayOfWeek) : names.GetShortestDayName(moment.DayOfWeek),
      'a' => moment.Hour < 12 ? names.AMDesignator : names.PMDesignator,
      'h' => Number(moment.Hour % 12 == 0 ? 12 : moment.Hour % 12, count),
      'H' => Number(moment.Hour, count),
      'K' => Number(moment.Hour % 12, count),
      'k' => Number(moment.Hour == 0 ? 24 : moment.Hour, count),
      'm' => Number(moment.Minute, count),
      's' => Number(moment.Second, count),
      'S' => (moment.Ticks % TimeSpan.TicksPerSecond).ToString("D7", CultureInfo.InvariantCulture).PadRight(count, '0')[..count],
      _ => throw FunctionArguments.Expression($"The date pattern letter '{letter}' is not supported."),
    };

  private static string Year(int year, int count) =>
    count == 2 ? (year % 100).ToString("D2", CultureInfo.InvariantCulture) : Number(year, count);

  private static string Month(int month, int count, DateTimeFormatInfo names) =>
    count switch
    {
      <= 2 => Number(month, count),
      3 => names.GetAbbreviatedMonthName(month),
      4 => names.GetMonthName(month),
      _ => names.GetMonthName(month)[..1],
    };

  private static string Number(int value, int count) => value.ToString("D" + count.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);

  // '' is one quote; text between single quotes is literal.
  private static int AppendQuoted(string pattern, int position, StringBuilder output)
  {
    if (position + 1 < pattern.Length && pattern[position + 1] == '\'')
    {
      output.Append('\'');
      return position + 2;
    }

    var index = position + 1;
    while (index < pattern.Length)
    {
      if (pattern[index] == '\'')
      {
        if (index + 1 < pattern.Length && pattern[index + 1] == '\'')
        {
          output.Append('\'');
          index += 2;
          continue;
        }

        return index + 1;
      }

      output.Append(pattern[index]);
      index++;
    }

    throw FunctionArguments.Expression("The date pattern has an unclosed quote.");
  }
}
