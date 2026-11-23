namespace CodeSoupCafe.A2UI.Core.Functions;

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using Jeffijoe.MessageFormat;

/// <summary>Formats a number in the current culture. decimals fixes the fraction digits; grouping defaults to true.</summary>
public sealed class FormatNumberFunction() : BasicFunction("formatNumber")
{
  public override JsonNode? Invoke(FunctionInvocation invocation)
  {
    var value = FunctionArguments.RequiredNumber(invocation.Arguments, ArgumentNames.Value);
    var decimals = FunctionArguments.Number(invocation.Arguments, ArgumentNames.Decimals);
    var isGrouped = FunctionArguments.Boolean(invocation.Arguments, ArgumentNames.Grouping, true);
    var digits = decimals is { } requested ? NumberFormatting.Digits(requested) : NumberFormatting.DefaultMaximumDigits;
    var format = decimals is not null
      ? (isGrouped ? "N" : "F") + digits.ToString(CultureInfo.InvariantCulture)
      : isGrouped ? "#,0.###" : "0.###";
    return JsonValue.Create(NumberFormatting.Format(value, digits, format, CultureInfo.CurrentCulture));
  }
}

/// <summary>Formats a number as money in the current culture, with the symbol and default digits of the ISO 4217 code.</summary>
public sealed class FormatCurrencyFunction() : BasicFunction("formatCurrency")
{
  public override JsonNode? Invoke(FunctionInvocation invocation)
  {
    var value = FunctionArguments.RequiredNumber(invocation.Arguments, ArgumentNames.Value);
    var code = FunctionArguments.RequiredText(invocation.Arguments, ArgumentNames.Currency).ToUpperInvariant();
    var decimals = FunctionArguments.Number(invocation.Arguments, ArgumentNames.Decimals);
    var isGrouped = FunctionArguments.Boolean(invocation.Arguments, ArgumentNames.Grouping, true);
    var numberFormat = (NumberFormatInfo)CultureInfo.CurrentCulture.NumberFormat.Clone();
    var currency = NumberFormatting.Currency(code);
    numberFormat.CurrencySymbol = currency.Symbol;
    if (!isGrouped)
    {
      numberFormat.CurrencyGroupSeparator = string.Empty;
    }

    var digits = decimals is { } requested ? NumberFormatting.Digits(requested) : currency.Digits;
    return JsonValue.Create(NumberFormatting.Format(value, digits, "C" + digits.ToString(CultureInfo.InvariantCulture), numberFormat));
  }
}

/// <summary>Formats a timestamp with a Unicode TR35 pattern. A value with an offset shows in local time; a wall-clock value shows as written.</summary>
public sealed class FormatDateFunction(TimeZoneInfo? timeZone = null) : BasicFunction("formatDate")
{
  public override JsonNode? Invoke(FunctionInvocation invocation)
  {
    var pattern = FunctionArguments.RequiredText(invocation.Arguments, ArgumentNames.Format);
    var moment = ReadMoment(invocation.Arguments[ArgumentNames.Value], timeZone ?? TimeZoneInfo.Local);
    return JsonValue.Create(Tr35DateFormat.Format(moment, pattern, CultureInfo.CurrentCulture));
  }

  // A number is Unix time in milliseconds, as a JavaScript Date takes it.
  private static DateTime ReadMoment(JsonNode? value, TimeZoneInfo zone)
  {
    switch (value)
    {
      case JsonValue number when number.GetValueKind() == JsonValueKind.Number:
        return TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeMilliseconds((long)DynamicValueResolver.ToDouble(number)), zone).DateTime;
      case JsonValue text when text.GetValueKind() == JsonValueKind.String:
        var written = text.GetValue<string>();
        if (!DateTimeOffset.TryParse(written, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed))
        {
          throw FunctionArguments.Expression($"formatDate cannot read '{written}' as a date.");
        }

        return HasOffset(written) ? TimeZoneInfo.ConvertTime(parsed, zone).DateTime : parsed.UtcDateTime;
      default:
        throw FunctionArguments.Expression("formatDate needs an ISO 8601 string or a number of milliseconds.");
    }
  }

  private static bool HasOffset(string written)
  {
    var time = written.IndexOf('T', StringComparison.OrdinalIgnoreCase);
    return time >= 0 && (written.EndsWith('Z') || written.EndsWith('z') || written.AsSpan(time).IndexOfAny('+', '-') >= 0);
  }
}

/// <summary>Picks the string for the CLDR plural category of the value in the current culture. other is the fallback.</summary>
public sealed class PluralizeFunction() : BasicFunction("pluralize")
{
  private const string CountArgument = "count";
  private static readonly string[] Categories = ["zero", "one", "two", "few", "many"];

  public override JsonNode? Invoke(FunctionInvocation invocation)
  {
    var value = FunctionArguments.RequiredNumber(invocation.Arguments, ArgumentNames.Value);
    var other = FunctionArguments.RequiredText(invocation.Arguments, ArgumentNames.Other);
    var given = Categories.Where(category => invocation.Arguments[category] is not null).ToArray();

    // The branches echo their own category, so MessageFormat's CLDR rules name the category.
    var branches = string.Concat(given.Select(category => $"{category} {{{category}}} "));
    var pattern = $"{{{CountArgument}, plural, {branches}other {{{ArgumentNames.Other}}}}}";
    var category = MessageFormatter.Format(pattern, new Dictionary<string, object?> { [CountArgument] = value }, CultureInfo.CurrentCulture);
    return JsonValue.Create(category == ArgumentNames.Other ? other : FunctionArguments.Text(invocation.Arguments, category) ?? other);
  }
}

internal static class NumberFormatting
{
  public const int DefaultMaximumDigits = 3;
  private const int MaximumDigits = 15;

  private const double DecimalLimit = 7.9e27;

  // Intl rounds the shortest decimal text half away from zero, so 1.005 gives 1.01; decimal keeps that text.
  public static string Format(double value, int digits, string format, IFormatProvider provider) =>
    Math.Abs(value) < DecimalLimit
      ? Math.Round((decimal)value, digits, MidpointRounding.AwayFromZero).ToString(format, provider)
      : Math.Round(value, digits, MidpointRounding.AwayFromZero).ToString(format, provider);
  private static readonly Lazy<Dictionary<string, (string Symbol, int Digits)>> Currencies = new(LoadCurrencies);

  public static int Digits(double requested) =>
    requested is >= 0 and <= MaximumDigits && requested == Math.Floor(requested)
      ? (int)requested
      : throw FunctionArguments.Expression($"decimals must be a whole number from 0 to {MaximumDigits}.");

  /// <summary>The symbol and digits of the code. The current culture wins when its region uses the code.</summary>
  public static (string Symbol, int Digits) Currency(string code)
  {
    var current = CultureInfo.CurrentCulture;
    if (!current.IsNeutralCulture && TryGetRegion(current.Name, out var currentRegion) && currentRegion.ISOCurrencySymbol == code)
    {
      return (current.NumberFormat.CurrencySymbol, current.NumberFormat.CurrencyDecimalDigits);
    }

    if (Currencies.Value.TryGetValue(code, out var known))
    {
      return known;
    }

    // Intl shows an unknown well-formed code as the code itself.
    return code.Length == 3 && code.All(char.IsAsciiLetterUpper) ? (code, 2) : throw FunctionArguments.Expression($"'{code}' is not an ISO 4217 currency code.");
  }

  private static Dictionary<string, (string Symbol, int Digits)> LoadCurrencies()
  {
    var currencies = new Dictionary<string, (string Symbol, int Digits)>(StringComparer.Ordinal);
    var homes = new HashSet<string>(StringComparer.Ordinal);
    foreach (var culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
    {
      if (!TryGetRegion(culture.Name, out var region))
      {
        continue;
      }

      // The home region of a code wins (US for USD, JP for JPY); otherwise the first culture that uses it.
      var entry = (culture.NumberFormat.CurrencySymbol, culture.NumberFormat.CurrencyDecimalDigits);
      var isHome = region.ISOCurrencySymbol.StartsWith(region.TwoLetterISORegionName, StringComparison.Ordinal);
      if (isHome && !homes.Contains(region.ISOCurrencySymbol))
      {
        currencies[region.ISOCurrencySymbol] = entry;
        homes.Add(region.ISOCurrencySymbol);
      }
      else
      {
        currencies.TryAdd(region.ISOCurrencySymbol, entry);
      }
    }

    return currencies;
  }

  private static bool TryGetRegion(string cultureName, out RegionInfo region)
  {
    try
    {
      region = new RegionInfo(cultureName);
      return true;
    }
    catch (ArgumentException)
    {
      region = RegionInfo.CurrentRegion;
      return false;
    }
  }
}

/// <summary>Argument names from the basic catalog function definitions.</summary>
public static class ArgumentNames
{
  public const string Value = "value";
  public const string Values = "values";
  public const string Pattern = "pattern";
  public const string Minimum = "min";
  public const string Maximum = "max";
  public const string Decimals = "decimals";
  public const string Grouping = "grouping";
  public const string Currency = "currency";
  public const string Format = "format";
  public const string Other = "other";
  public const string Url = "url";
}
