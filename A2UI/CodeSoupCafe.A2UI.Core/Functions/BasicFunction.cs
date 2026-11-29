namespace CodeSoupCafe.A2UI.Core.Functions;

using System.Text.Json;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Catalogs;
using CodeSoupCafe.A2UI.Core.Protocol;

/// <summary>A basic catalog function. Its definition and its user activation flag come from the embedded catalog, not from code.</summary>
public abstract class BasicFunction : IRendererFunction
{
  private const string RequiresUserActivationProperty = "requiresUserActivation";
  private readonly JsonObject definition;

  protected BasicFunction(string name)
  {
    Name = name;
    definition = BasicCatalogDocument.FunctionDefinition(name);
    RequiresUserActivation = definition[RequiresUserActivationProperty] is JsonValue flag && flag.GetValueKind() == JsonValueKind.True;
  }

  public string Name { get; }

  public FunctionCallers AllowedCallers => FunctionCallers.Renderer;

  public bool RequiresUserActivation { get; }

  public JsonObject Definition => (JsonObject)definition.DeepClone();

  public abstract JsonNode? Invoke(FunctionInvocation invocation);
}

/// <summary>Reads resolved function arguments by name. A wrong type fails with EXPRESSION_ERROR.</summary>
public static class FunctionArguments
{
  public static string? Text(JsonObject arguments, string name) => DynamicValueResolver.ToText(arguments[name]);

  public static string RequiredText(JsonObject arguments, string name) =>
    Text(arguments, name) ?? throw Expression($"The argument '{name}' is required.");

  public static double? Number(JsonObject arguments, string name) =>
    arguments[name] switch
    {
      null => null,
      JsonValue value when value.GetValueKind() == JsonValueKind.Number => DynamicValueResolver.ToDouble(value),
      var other => throw Expression($"The argument '{name}' must be a number, not {other.GetValueKind()}."),
    };

  public static double RequiredNumber(JsonObject arguments, string name) =>
    Number(arguments, name) ?? throw Expression($"The argument '{name}' is required.");

  /// <summary>A DynamicBoolean argument, coerced by the spec table. A missing or null argument takes the default.</summary>
  public static bool Boolean(JsonObject arguments, string name, bool defaultValue) =>
    arguments[name] is null ? defaultValue : DynamicValueResolver.ToBoolean(arguments[name]);

  public static A2UIProtocolException Expression(string message) => new(A2UIErrorCodes.ExpressionError, message);
}

/// <summary>Builds ValidationResult objects.</summary>
public static class ValidationResults
{
  public const string ValidProperty = "valid";
  public const string MessageProperty = "message";
  public const string SeverityProperty = "severity";
  public const string ErrorSeverity = "error";

  public static JsonObject Of(bool isValid) => new() { [ValidProperty] = isValid };
}
