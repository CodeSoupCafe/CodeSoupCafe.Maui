namespace CodeSoupCafe.A2UI.Core.Functions;

using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Protocol;

/// <summary>The basic catalog formatString: ${/absolute}, ${relative}, and ${name(key:value, ...)} with nested ${...}. \${ is a literal ${.</summary>
public sealed class FormatStringFunction() : BasicFunction(FunctionName)
{
  public const string FunctionName = "formatString";
  private const string ValueArgument = "value";
  private const char NoQuote = '\0';

  public override JsonNode? Invoke(FunctionInvocation invocation)
  {
    var context = invocation.Binding ?? throw Expression("formatString needs a surface to bind against.");
    var template = DynamicValueResolver.ToText(invocation.Arguments[ValueArgument]) ?? string.Empty;
    return JsonValue.Create(Format(template, context, invocation.Resolver));
  }

  internal static string Format(string template, ResolutionContext context, DynamicValueResolver resolver)
  {
    var text = new StringBuilder(template.Length);
    var position = 0;
    while (position < template.Length)
    {
      if (template[position] == '\\' && StartsInterpolation(template, position + 1))
      {
        text.Append("${");
        position += 3;
      }
      else if (StartsInterpolation(template, position))
      {
        var close = FindClose(template, position + 2);
        text.Append(DynamicValueResolver.ToText(Evaluate(template[(position + 2)..close], context, resolver)));
        position = close + 1;
      }
      else
      {
        text.Append(template[position]);
        position++;
      }
    }

    return text.ToString();
  }

  private static JsonNode? Evaluate(string expression, ResolutionContext context, DynamicValueResolver resolver)
  {
    var trimmed = expression.Trim();
    if (StartsInterpolation(trimmed, 0) && FindClose(trimmed, 2) == trimmed.Length - 1)
    {
      return Evaluate(trimmed[2..^1], context, resolver);
    }

    var open = trimmed.IndexOf('(');
    if (open > 0 && trimmed.EndsWith(')') && trimmed[..open].All(character => char.IsLetterOrDigit(character) || character == '_'))
    {
      return EvaluateCall(trimmed[..open], trimmed[(open + 1)..^1], context, resolver);
    }

    return resolver.ReadPath(trimmed, context);
  }

  private static JsonNode? EvaluateCall(string name, string argumentList, ResolutionContext context, DynamicValueResolver resolver)
  {
    var arguments = new JsonObject();
    foreach (var argument in SplitTopLevel(argumentList, ',').Select(part => part.Trim()).Where(part => part.Length > 0))
    {
      var colon = IndexOfTopLevel(argument, ':');
      if (colon <= 0)
      {
        throw Expression($"The formatString argument '{argument}' needs a name, as in name:value.");
      }

      arguments[argument[..colon].Trim()] = ParseArgument(argument[(colon + 1)..].Trim(), context, resolver);
    }

    return resolver.InvokeFunction(name, null, arguments, context);
  }

  private static JsonNode? ParseArgument(string value, ResolutionContext context, DynamicValueResolver resolver)
  {
    if (value.Length >= 2 && value[0] is '\'' or '"' && value[^1] == value[0])
    {
      return JsonValue.Create(value[1..^1]);
    }

    if (value == "null")
    {
      return null;
    }

    if (StartsInterpolation(value, 0))
    {
      return Evaluate(value, context, resolver);
    }

    if (bool.TryParse(value, out var flag))
    {
      return JsonValue.Create(flag);
    }

    if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
    {
      return JsonValue.Create(number);
    }

    throw Expression($"The formatString value '{value}' must be quoted, a number, true, false, or ${{...}}.");
  }

  private static bool StartsInterpolation(string text, int position) =>
    position + 1 < text.Length && text[position] == '$' && text[position + 1] == '{';

  // The index of the brace that closes an interpolation whose content starts at start.
  private static int FindClose(string text, int start)
  {
    var depth = 1;
    var quote = NoQuote;
    for (var position = start; position < text.Length; position++)
    {
      var quoted = quote != NoQuote;
      if (text[position] is '\'' or '"' && (!quoted || text[position] == quote))
      {
        quote = quoted ? NoQuote : text[position];
      }
      else if (!quoted && StartsInterpolation(text, position))
      {
        depth++;
        position++;
      }
      else if (!quoted && text[position] == '}' && --depth == 0)
      {
        return position;
      }
    }

    throw Expression("A formatString interpolation has no closing brace.");
  }

  private static IEnumerable<string> SplitTopLevel(string text, char separator)
  {
    var start = 0;
    while (IndexOfTopLevel(text, separator, start) is var index && index >= 0)
    {
      yield return text[start..index];
      start = index + 1;
    }

    yield return text[start..];
  }

  private static int IndexOfTopLevel(string text, char target, int start = 0)
  {
    var depth = 0;
    var quote = NoQuote;
    for (var position = start; position < text.Length; position++)
    {
      var character = text[position];
      var quoted = quote != NoQuote;
      if (character is '\'' or '"' && (!quoted || character == quote))
      {
        quote = quoted ? NoQuote : character;
      }
      else if (!quoted && (character is '(' or '{'))
      {
        depth++;
      }
      else if (!quoted && (character is ')' or '}'))
      {
        depth--;
      }
      else if (!quoted && depth == 0 && character == target)
      {
        return position;
      }
    }

    return -1;
  }

  private static A2UIProtocolException Expression(string message) => new(A2UIErrorCodes.ExpressionError, message);
}
