namespace CodeSoupCafe.A2UI.Core.Catalogs;

using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Protocol;

/// <summary>The official v1.0 basic catalog definition (Apache 2.0, a2ui.org), embedded as it was published.</summary>
public static class BasicCatalogDocument
{
  public const string ComponentsProperty = "components";
  public const string FunctionsProperty = "functions";
  private const string ResourceName = "CodeSoupCafe.A2UI.Core.Catalogs.basic_catalog.json";

  private static readonly Lazy<JsonObject> Document = new(Load);

  /// <summary>A copy of the whole catalog document.</summary>
  public static JsonObject Definition => (JsonObject)Document.Value.DeepClone();

  public static IReadOnlyList<string> ComponentNames => Names(ComponentsProperty);

  public static IReadOnlyList<string> FunctionNames => Names(FunctionsProperty);

  /// <summary>A copy of one component schema. An unknown name is a programming error.</summary>
  public static JsonObject ComponentDefinition(string name) => Entry(ComponentsProperty, name);

  /// <summary>A copy of one function definition. An unknown name is a programming error.</summary>
  public static JsonObject FunctionDefinition(string name) => Entry(FunctionsProperty, name);

  private static JsonObject Entry(string section, string name) =>
    Document.Value[section]?[name] is JsonObject entry
      ? (JsonObject)entry.DeepClone()
      : throw new KeyNotFoundException($"The basic catalog has no {section} entry '{name}'.");

  private static IReadOnlyList<string> Names(string section) =>
    Document.Value[section] is JsonObject entries ? entries.Select(entry => entry.Key).ToArray() : [];

  private static JsonObject Load()
  {
    using var stream = typeof(BasicCatalogDocument).Assembly.GetManifestResourceStream(ResourceName)
      ?? throw new InvalidOperationException($"The embedded resource '{ResourceName}' is missing.");
    var document = JsonNode.Parse(stream) as JsonObject ?? throw new InvalidOperationException("The basic catalog is not a JSON object.");
    var catalogId = document["catalogId"]?.GetValue<string>();
    return catalogId == A2UIConstants.BasicCatalogId
      ? document
      : throw new InvalidOperationException($"The embedded catalog id '{catalogId}' is not '{A2UIConstants.BasicCatalogId}'.");
  }
}
