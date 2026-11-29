namespace CodeSoupCafe.A2UI.Core.Functions;

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CodeSoupCafe.A2UI.Core.Binding;

/// <summary>Valid when the value is not null, not "", and not [].</summary>
public sealed class RequiredFunction() : BasicFunction("required")
{
  public override JsonNode? Invoke(FunctionInvocation invocation) =>
    ValidationResults.Of(invocation.Arguments[ArgumentNames.Value] switch
    {
      null => false,
      JsonValue text when text.GetValueKind() == JsonValueKind.String => text.GetValue<string>().Length > 0,
      JsonArray items => items.Count > 0,
      _ => true,
    });
}

/// <summary>Valid when the value matches the pattern in the A2UI regex dialect, with search semantics.</summary>
public sealed class RegexFunction() : BasicFunction("regex")
{
  public override JsonNode? Invoke(FunctionInvocation invocation)
  {
    var pattern = FunctionArguments.RequiredText(invocation.Arguments, ArgumentNames.Pattern);
    var value = FunctionArguments.Text(invocation.Arguments, ArgumentNames.Value) ?? string.Empty;
    return ValidationResults.Of(A2UIRegexDialect.IsMatch(pattern, value));
  }
}

/// <summary>Valid when the string length is inside min and max. The length counts UTF-16 units, as the web renderer does.</summary>
public sealed class LengthFunction() : BasicFunction("length")
{
  public override JsonNode? Invoke(FunctionInvocation invocation)
  {
    var minimum = FunctionArguments.Number(invocation.Arguments, ArgumentNames.Minimum);
    var maximum = FunctionArguments.Number(invocation.Arguments, ArgumentNames.Maximum);
    if (minimum is null && maximum is null)
    {
      throw FunctionArguments.Expression("length needs min, max, or both.");
    }

    var length = (FunctionArguments.Text(invocation.Arguments, ArgumentNames.Value) ?? string.Empty).Length;
    return ValidationResults.Of(length >= (minimum ?? double.NegativeInfinity) && length <= (maximum ?? double.PositiveInfinity));
  }
}

/// <summary>Valid when the value parses as a number inside min and max. Text from an input parses in the invariant culture.</summary>
public sealed class NumericFunction() : BasicFunction("numeric")
{
  public override JsonNode? Invoke(FunctionInvocation invocation)
  {
    var minimum = FunctionArguments.Number(invocation.Arguments, ArgumentNames.Minimum);
    var maximum = FunctionArguments.Number(invocation.Arguments, ArgumentNames.Maximum);
    if (minimum is null && maximum is null)
    {
      throw FunctionArguments.Expression("numeric needs min, max, or both.");
    }

    var parsed = invocation.Arguments[ArgumentNames.Value] switch
    {
      JsonValue number when number.GetValueKind() == JsonValueKind.Number => DynamicValueResolver.ToDouble(number),
      JsonValue text when text.GetValueKind() == JsonValueKind.String && double.TryParse(text.GetValue<string>(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) => value,
      _ => (double?)null,
    };

    return ValidationResults.Of(parsed is { } candidate && !double.IsNaN(candidate) && candidate >= (minimum ?? double.NegativeInfinity) && candidate <= (maximum ?? double.PositiveInfinity));
  }
}

/// <summary>Valid when the value matches the guide's email pattern: ^[^\s@]+@[^\s@]+\.[^\s@]+$.</summary>
public sealed partial class EmailFunction() : BasicFunction("email")
{
  public override JsonNode? Invoke(FunctionInvocation invocation) =>
    ValidationResults.Of(EmailPattern().IsMatch(FunctionArguments.Text(invocation.Arguments, ArgumentNames.Value) ?? string.Empty));

  [GeneratedRegex(@"\A[^\s@]+@[^\s@]+\.[^\s@]+\z", RegexOptions.CultureInvariant)]
  private static partial Regex EmailPattern();
}
