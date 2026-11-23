namespace CodeSoupCafe.A2UI.Core.Binding;

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.A2UI.Core.Surfaces;

/// <summary>Resolves Dynamic* values (a literal, an @path binding, or an @call), and ChildList references.</summary>
public sealed class DynamicValueResolver(IFunctionRegistry functions)
{
  private const string CatalogIdProperty = "catalogId";
  private const string ArgsProperty = "args";
  private const string ComponentIdProperty = "componentId";
  private const string PathProperty = "path";
  private const string ValidProperty = "valid";
  private const string OffsetProperty = "offset";

  public IFunctionRegistry Functions { get; } = functions;

  /// <summary>The resolved value. A returned node is a copy the caller owns.</summary>
  public JsonNode? Resolve(JsonNode? value, ResolutionContext context)
  {
    // Array items can be dynamic, such as the DynamicBoolean values of and/or.
    if (value is JsonArray items)
    {
      return new JsonArray(items.Select(item => Resolve(item, context)).ToArray());
    }

    if (value is not JsonObject dynamicObject)
    {
      return value?.DeepClone();
    }

    if (dynamicObject.TryGetPropertyValue(A2UIConstants.PathDirective, out var pathNode))
    {
      return ReadPath(ReadText(pathNode, A2UIConstants.PathDirective), context);
    }

    if (dynamicObject.TryGetPropertyValue(A2UIConstants.CallDirective, out var callNode))
    {
      return InvokeCall(dynamicObject, ReadText(callNode, A2UIConstants.CallDirective), context);
    }

    return Unescape(dynamicObject);
  }

  public string? ResolveString(JsonNode? value, ResolutionContext context) => ToText(Resolve(value, context));

  public double? ResolveNumber(JsonNode? value, ResolutionContext context) =>
    Resolve(value, context) switch
    {
      null => null,
      JsonValue number when number.GetValueKind() == JsonValueKind.Number => ToDouble(number),
      var other => throw Expression($"A DynamicNumber resolved to {other.GetValueKind()}, not a number."),
    };

  public bool ResolveBoolean(JsonNode? value, ResolutionContext context) => ToBoolean(Resolve(value, context));

  /// <summary>The v1.0 DynamicBoolean coercion table: ValidationResult to valid, "true"/"false" in any case, 0 is false, anything else false.</summary>
  public static bool ToBoolean(JsonNode? value) =>
    value switch
    {
      JsonValue flag when flag.GetValueKind() is JsonValueKind.True or JsonValueKind.False => flag.GetValue<bool>(),
      JsonValue text when text.GetValueKind() == JsonValueKind.String => string.Equals(text.GetValue<string>(), "true", StringComparison.OrdinalIgnoreCase),
      JsonValue number when number.GetValueKind() == JsonValueKind.Number => ToDouble(number) != 0,
      JsonObject result when result[ValidProperty] is JsonValue valid && valid.GetValueKind() is JsonValueKind.True or JsonValueKind.False => valid.GetValue<bool>(),
      _ => false,
    };

  public IReadOnlyList<string> ResolveStringList(JsonNode? value, ResolutionContext context) =>
    Resolve(value, context) switch
    {
      null => [],
      JsonArray items => items.Select(item => ToText(item) ?? string.Empty).ToArray(),
      var other => throw Expression($"A DynamicStringList resolved to {other.GetValueKind()}, not an array."),
    };

  /// <summary>A static id array, or a template with componentId and path. A missing component is a placeholder child.</summary>
  public IReadOnlyList<ResolvedChild> ResolveChildren(JsonNode? childList, ResolutionContext context) =>
    childList switch
    {
      null => [],
      JsonArray ids => ids.Select(id => ResolveChild(ReadText(id, ComponentIdProperty), context.Scope, context.Surface)).ToArray(),
      JsonObject template => ResolveTemplate(template, context),
      _ => throw new A2UIProtocolException(A2UIErrorCodes.ValidationFailed, "A ChildList must be an id array or a template object."),
    };

  /// <summary>One child slot such as Card.child. Null id means no child.</summary>
  public ResolvedChild? ResolveSingleChild(JsonNode? componentId, ResolutionContext context) =>
    componentId is null ? null : ResolveChild(ReadText(componentId, ComponentIdProperty), context.Scope, context.Surface);

  /// <summary>Runs a named function with arguments that are already resolved. Enforces the caller and user activation rules.</summary>
  public JsonNode? InvokeFunction(string name, string? catalogId, JsonObject arguments, ResolutionContext context)
  {
    if (name == A2UIConstants.IndexFunction)
    {
      var offset = arguments[OffsetProperty] is JsonValue offsetValue && offsetValue.GetValueKind() == JsonValueKind.Number ? ToDouble(offsetValue) : 0;
      return context.Scope.Index is not { } index
        ? throw Expression("@index is only defined inside a ChildList template.")
        : offset == Math.Floor(offset) ? JsonValue.Create(index + (int)offset) : JsonValue.Create(index + offset);
    }

    var resolvedCatalog = catalogId ?? context.Surface.CatalogId;
    if (!Functions.TryGet(resolvedCatalog, name, out var function))
    {
      throw Expression($"No function '{name}' in catalog '{resolvedCatalog}'.");
    }

    if (!function.AllowedCallers.HasFlag(FunctionCallers.Renderer))
    {
      throw Expression($"Function '{name}' is for the agent only and cannot be bound in the UI.");
    }

    if (function.RequiresUserActivation && !context.IsUserActivation)
    {
      throw Expression($"Function '{name}' runs only from a user gesture.");
    }

    try
    {
      return function.Invoke(new FunctionInvocation(arguments, FunctionCallers.Renderer, context, this));
    }
    catch (Exception exception) when (exception is not (A2UIProtocolException or OperationCanceledException))
    {
      // Any other fault in a function is an expression error, so the component still draws.
      throw new A2UIProtocolException(A2UIErrorCodes.ExpressionError, $"Function '{name}' failed: {exception.Message}", exception);
    }
  }

  /// <summary>Reads a data path in the scope, and records the absolute path for subscriptions.</summary>
  public JsonNode? ReadPath(string path, ResolutionContext context)
  {
    var absolute = context.Scope.Resolve(path);
    context.ReadPaths?.Add(absolute);
    return context.Surface.DataModel.Get(absolute);
  }

  /// <summary>Text form for display: strings as they are, numbers in the invariant culture, JSON for objects and arrays.</summary>
  public static string? ToText(JsonNode? node) =>
    node switch
    {
      null => null,
      JsonValue text when text.GetValueKind() == JsonValueKind.String => text.GetValue<string>(),
      JsonValue number when number.GetValueKind() == JsonValueKind.Number => ToDouble(number).ToString(CultureInfo.InvariantCulture),
      JsonValue flag when flag.GetValueKind() is JsonValueKind.True or JsonValueKind.False => flag.GetValue<bool>() ? "true" : "false",
      _ => node.ToJsonString(),
    };

  // Works for parsed numbers and for numbers built from any CLR numeric type.
  public static double ToDouble(JsonValue number) => double.Parse(number.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture);

  private JsonNode? InvokeCall(JsonObject call, string name, ResolutionContext context)
  {
    RejectUnknownDirectives(call);
    var catalogId = call[CatalogIdProperty] is JsonValue catalog ? ReadText(catalog, CatalogIdProperty) : null;
    var arguments = new JsonObject();
    if (call[ArgsProperty] is JsonObject argumentValues)
    {
      foreach (var (key, argument) in argumentValues)
      {
        arguments[key] = Resolve(argument, context);
      }
    }

    return InvokeFunction(name, catalogId, arguments, context);
  }

  private IReadOnlyList<ResolvedChild> ResolveTemplate(JsonObject template, ResolutionContext context)
  {
    var componentId = ReadText(template[ComponentIdProperty], ComponentIdProperty);
    var arrayPath = context.Scope.Resolve(ReadText(template[PathProperty], PathProperty));
    context.ReadPaths?.Add(arrayPath);
    if (context.Surface.DataModel.Get(arrayPath) is not JsonArray items)
    {
      return [];
    }

    return Enumerable.Range(0, items.Count).Select(index => ResolveChild(componentId, context.Scope.ForItem(arrayPath, index), context.Surface)).ToArray();
  }

  private static ResolvedChild ResolveChild(string componentId, BindingScope scope, Surface surface) =>
    new(componentId, surface.TryGetComponent(componentId, out var node) ? node : null, scope);

  // A literal object: "@@name" means the literal key "@name". Any other single-@ key is reserved and rejected.
  private static JsonObject Unescape(JsonObject literal)
  {
    RejectUnknownDirectives(literal);
    var copy = new JsonObject();
    foreach (var (key, child) in literal)
    {
      var name = key.StartsWith(A2UIConstants.EscapedDirectivePrefix, StringComparison.Ordinal) ? key[1..] : key;
      copy[name] = child is JsonObject nested ? Unescape(nested) : child?.DeepClone();
    }

    return copy;
  }

  private static void RejectUnknownDirectives(JsonObject dynamicObject)
  {
    foreach (var key in dynamicObject.Select(entry => entry.Key))
    {
      var isSingleAt = key.StartsWith(A2UIConstants.DirectivePrefix, StringComparison.Ordinal) && !key.StartsWith(A2UIConstants.EscapedDirectivePrefix, StringComparison.Ordinal);
      if (isSingleAt && key is not (A2UIConstants.PathDirective or A2UIConstants.CallDirective))
      {
        throw new A2UIProtocolException(A2UIErrorCodes.ValidationFailed, $"'{key}' is a reserved directive that A2UI v1.0 does not define.");
      }
    }
  }

  private static string ReadText(JsonNode? node, string propertyName) =>
    node is JsonValue value && value.TryGetValue<string>(out var text)
      ? text
      : throw new A2UIProtocolException(A2UIErrorCodes.ValidationFailed, $"'{propertyName}' must be a string.");

  private static A2UIProtocolException Expression(string message) => new(A2UIErrorCodes.ExpressionError, message);
}
