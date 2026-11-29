namespace CodeSoupCafe.A2UI.Core.Catalogs;

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;

/// <summary>One catalog to write: its id, the component schemas by name, and the functions it registers.</summary>
public sealed record CatalogContent(string CatalogId, IReadOnlyDictionary<string, JsonObject> Components, IReadOnlyList<IRendererFunction> Functions)
{
  public string? Title { get; init; }

  public string? Description { get; init; }

  public string? Instructions { get; init; }
}

/// <summary>Writes a v1.0 catalog definition from what is registered, for the capabilities exchange and constrained decoding.</summary>
public static partial class CatalogSchemaWriter
{
  public const string SchemaDialect = "https://json-schema.org/draft/2020-12/schema";
  public const string AnyComponentDefinition = "anyComponent";
  public const string AnyFunctionDefinition = "anyFunction";
  private const string DefinitionsProperty = "$defs";
  private const string AllowedCallersProperty = "allowedCallers";
  private const string ComponentDiscriminator = "component";
  private const string CommonTypesRelativeReference = "\"common_types.json#";
  private const string CommonTypesAbsoluteReference = "\"" + A2UIConstants.CommonTypesSchemaId + "#";

  private static readonly IReadOnlyDictionary<FunctionCallers, string> CallerNames = new Dictionary<FunctionCallers, string>
  {
    [FunctionCallers.Renderer] = "rendererOnly",
    [FunctionCallers.Agent] = "agentOnly",
    [FunctionCallers.RendererOrAgent] = "rendererOrAgent",
  };

  public static JsonObject Write(CatalogContent content)
  {
    ArgumentNullException.ThrowIfNull(content);
    var components = new JsonObject();
    foreach (var (name, schema) in content.Components.OrderBy(entry => entry.Key, StringComparer.Ordinal))
    {
      components[name] = schema.DeepClone();
    }

    var functions = new JsonObject();
    foreach (var function in content.Functions.OrderBy(function => function.Name, StringComparer.Ordinal))
    {
      var definition = function.Definition;
      definition[AllowedCallersProperty] = CallerNames.GetValueOrDefault(function.AllowedCallers)
        ?? throw new InvalidOperationException($"Function '{function.Name}' has no caller, so no catalog can list it.");
      functions[function.Name] = definition;
    }

    var catalog = new JsonObject
    {
      ["$schema"] = SchemaDialect,
      ["$id"] = content.CatalogId,
      ["protocolVersion"] = A2UIConstants.ProtocolVersion,
      ["catalogId"] = content.CatalogId,
    };
    AddText(catalog, "title", content.Title);
    AddText(catalog, "description", content.Description);
    AddText(catalog, "instructions", content.Instructions);
    catalog[BasicCatalogDocument.ComponentsProperty] = Absolute(components, content.CatalogId);
    catalog[BasicCatalogDocument.FunctionsProperty] = Absolute(functions, content.CatalogId);
    catalog[DefinitionsProperty] = Definitions(components, functions);
    return catalog;
  }

  // Basic schemas point at common_types.json by a relative path; under another $id it must be the absolute $id.
  private static JsonObject Absolute(JsonObject entries, string catalogId) =>
    catalogId == A2UIConstants.BasicCatalogId
      ? entries
      : (JsonObject)JsonNode.Parse(entries.ToJsonString().Replace(CommonTypesRelativeReference, CommonTypesAbsoluteReference, StringComparison.Ordinal))!;

  // anyComponent and anyFunction list every entry; any other local $defs an entry uses comes from the basic catalog.
  private static JsonObject Definitions(JsonObject components, JsonObject functions)
  {
    var definitions = new JsonObject
    {
      [AnyComponentDefinition] = new JsonObject
      {
        ["oneOf"] = References(BasicCatalogDocument.ComponentsProperty, components),
        ["discriminator"] = new JsonObject { ["propertyName"] = ComponentDiscriminator },
      },
      [AnyFunctionDefinition] = new JsonObject { ["oneOf"] = References(BasicCatalogDocument.FunctionsProperty, functions) },
    };

    var shared = BasicCatalogDocument.Definition[DefinitionsProperty] as JsonObject ?? [];
    var used = LocalDefinitionReference().Matches(components.ToJsonString() + functions.ToJsonString()).Select(match => match.Groups[1].Value).Distinct(StringComparer.Ordinal);
    foreach (var name in used.Where(name => name is not (AnyComponentDefinition or AnyFunctionDefinition)))
    {
      definitions[name] = shared[name]?.DeepClone() ?? throw new InvalidOperationException($"A catalog entry uses '#/$defs/{name}', which neither the catalog nor the basic catalog defines.");
    }

    return definitions;
  }

  private static JsonArray References(string section, JsonObject entries) =>
    new(entries.Select(entry => (JsonNode?)new JsonObject { ["$ref"] = $"#/{section}/{entry.Key}" }).ToArray());

  private static void AddText(JsonObject catalog, string name, string? value)
  {
    if (!string.IsNullOrEmpty(value))
    {
      catalog[name] = value;
    }
  }

  [GeneratedRegex("\"#/\\$defs/([A-Za-z0-9_]+)\"")]
  private static partial Regex LocalDefinitionReference();
}

/// <summary>Builds the a2uiRendererCapabilities payload a transport sends to the agent.</summary>
public static class RendererCapabilities
{
  public const string MetadataKey = "a2uiRendererCapabilities";

  /// <summary>Inline catalogs go only to an agent that accepts them; pass none otherwise.</summary>
  public static JsonObject Build(IEnumerable<string> supportedCatalogIds, IEnumerable<JsonObject>? inlineCatalogs = null)
  {
    ArgumentNullException.ThrowIfNull(supportedCatalogIds);
    var version = new JsonObject
    {
      ["supportedCatalogIds"] = new JsonArray(supportedCatalogIds.Distinct(StringComparer.Ordinal).Select(id => (JsonNode?)JsonValue.Create(id)).ToArray()),
    };
    var inline = inlineCatalogs?.Select(catalog => (JsonNode?)catalog.DeepClone()).ToArray() ?? [];
    if (inline.Length > 0)
    {
      version["inlineCatalogs"] = new JsonArray(inline);
    }

    return new JsonObject { [A2UIConstants.ProtocolVersion] = version };
  }
}
