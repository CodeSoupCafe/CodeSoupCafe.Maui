namespace CodeSoupCafe.A2UI.Core.Catalogs;

using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Protocol;

/// <summary>The official v1.0 common types definition (Apache 2.0, a2ui.org), embedded as it was published.</summary>
public static class CommonTypesDocument
{
  public const string DefinitionsProperty = "$defs";
  private const string ResourceName = "CodeSoupCafe.A2UI.Core.Catalogs.common_types.json";

  private static readonly Lazy<JsonObject> Document = new(Load);

  /// <summary>The names of the common types, such as DynamicString.</summary>
  public static IReadOnlyList<string> TypeNames =>
    Document.Value[DefinitionsProperty] is JsonObject definitions ? definitions.Select(entry => entry.Key).ToArray() : [];

  /// <summary>A copy of one common type. An unknown name is a programming error.</summary>
  public static JsonObject TypeDefinition(string name) =>
    Document.Value[DefinitionsProperty]?[name] is JsonObject definition
      ? (JsonObject)definition.DeepClone()
      : throw new KeyNotFoundException($"The common types have no entry '{name}'.");

  private static JsonObject Load()
  {
    using var stream = typeof(CommonTypesDocument).Assembly.GetManifestResourceStream(ResourceName)
      ?? throw new InvalidOperationException($"The embedded resource '{ResourceName}' is missing.");
    var document = JsonNode.Parse(stream) as JsonObject ?? throw new InvalidOperationException("The common types are not a JSON object.");
    var id = document["$id"]?.GetValue<string>();
    return id == A2UIConstants.CommonTypesSchemaId
      ? document
      : throw new InvalidOperationException($"The embedded common types id '{id}' is not '{A2UIConstants.CommonTypesSchemaId}'.");
  }
}
