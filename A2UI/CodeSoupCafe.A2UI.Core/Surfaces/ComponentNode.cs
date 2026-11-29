namespace CodeSoupCafe.A2UI.Core.Surfaces;

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CodeSoupCafe.A2UI.Core.Protocol;

/// <summary>One component of the flat list. Properties holds the whole wire object, so an adapter reads any property it knows.</summary>
public sealed partial record ComponentNode(string Id, string Component, string? CatalogId, JsonObject Properties)
{
  public const string IdProperty = "id";
  public const string ComponentProperty = "component";
  public const string CatalogIdProperty = "@catalogId";
  public const string AccessibilityProperty = "@accessibility";

  public JsonNode? this[string propertyName] => Properties.TryGetPropertyValue(propertyName, out var value) ? value : null;

  /// <summary>Reads id, component and @catalogId. Throws VALIDATION_FAILED when they are missing or the id breaks the UAX #31 naming rule.</summary>
  public static ComponentNode FromWire(JsonObject wire)
  {
    ArgumentNullException.ThrowIfNull(wire);
    var id = ReadString(wire, IdProperty) ?? throw Invalid("A component has no id.");
    var component = ReadString(wire, ComponentProperty) ?? throw Invalid($"Component '{id}' has no component name.");
    if (!IsValidName(id))
    {
      throw Invalid($"Component id '{id}' breaks the catalog entity naming rule (UAX #31).");
    }

    return new ComponentNode(id, component, ReadString(wire, CatalogIdProperty), (JsonObject)wire.DeepClone());
  }

  /// <summary>UAX #31 identifier: a letter or underscore first, then letters, digits, marks, or connector punctuation.</summary>
  public static bool IsValidName(string name) => IdentifierPattern().IsMatch(name);

  private static string? ReadString(JsonObject wire, string propertyName) =>
    wire.TryGetPropertyValue(propertyName, out var value) && value is JsonValue jsonValue && jsonValue.TryGetValue<string>(out var text) && text.Length > 0 ? text : null;

  private static A2UIProtocolException Invalid(string message) => new(A2UIErrorCodes.ValidationFailed, message);

  [GeneratedRegex(@"^[\p{L}\p{Nl}_][\p{L}\p{Nl}\p{Mn}\p{Mc}\p{Nd}\p{Pc}]*$")]
  private static partial Regex IdentifierPattern();
}

/// <summary>A child slot after resolution. Node is null when the referenced component has not arrived yet (a placeholder).</summary>
public sealed record ResolvedChild(string ComponentId, ComponentNode? Node, Binding.BindingScope Scope)
{
  public bool IsPlaceholder => Node is null;

  /// <summary>Stable per template item, so a host can reuse the view for the same item.</summary>
  public string Key => Scope.BasePath.Length == 0 ? ComponentId : $"{ComponentId}@{Scope.BasePath}";
}
