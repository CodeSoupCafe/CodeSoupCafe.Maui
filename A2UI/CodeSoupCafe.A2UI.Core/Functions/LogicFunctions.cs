namespace CodeSoupCafe.A2UI.Core.Functions;

using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Protocol;

/// <summary>True when every value coerces to true. Needs two values or more.</summary>
public sealed class AndFunction() : BasicFunction("and")
{
  public override JsonNode? Invoke(FunctionInvocation invocation) => JsonValue.Create(LogicValues.Read(invocation, Name).All(value => value));
}

/// <summary>True when any value coerces to true. Needs two values or more.</summary>
public sealed class OrFunction() : BasicFunction("or")
{
  public override JsonNode? Invoke(FunctionInvocation invocation) => JsonValue.Create(LogicValues.Read(invocation, Name).Any(value => value));
}

/// <summary>The negation of the coerced value.</summary>
public sealed class NotFunction() : BasicFunction("not")
{
  public override JsonNode? Invoke(FunctionInvocation invocation) =>
    JsonValue.Create(!DynamicValueResolver.ToBoolean(invocation.Arguments[ArgumentNames.Value]));
}

internal static class LogicValues
{
  private const int MinimumCount = 2;

  public static IReadOnlyList<bool> Read(FunctionInvocation invocation, string name) =>
    invocation.Arguments[ArgumentNames.Values] is JsonArray { Count: >= MinimumCount } values
      ? values.Select(DynamicValueResolver.ToBoolean).ToArray()
      : throw FunctionArguments.Expression($"{name} needs a values array with {MinimumCount} items or more.");
}

/// <summary>Opens a URL on the platform. The host supplies it, so Core stays free of any UI framework.</summary>
public interface IUrlOpener
{
  void Open(Uri url);
}

/// <summary>Opens an absolute http or https URL. The catalog marks it user activation only; any other scheme fails with EXPRESSION_ERROR.</summary>
public sealed class OpenUrlFunction(IUrlOpener? urlOpener) : BasicFunction("openUrl")
{
  public override JsonNode? Invoke(FunctionInvocation invocation)
  {
    var written = FunctionArguments.RequiredText(invocation.Arguments, ArgumentNames.Url);
    if (!Uri.TryCreate(written, UriKind.Absolute, out var url) || (url.Scheme != Uri.UriSchemeHttps && url.Scheme != Uri.UriSchemeHttp))
    {
      throw FunctionArguments.Expression($"openUrl opens only absolute http or https URLs, not '{written}'.");
    }

    if (urlOpener is null)
    {
      throw new A2UIProtocolException(A2UIErrorCodes.ExecutionError, "This renderer has no URL opener for openUrl.");
    }

    urlOpener.Open(url);
    return null;
  }
}
