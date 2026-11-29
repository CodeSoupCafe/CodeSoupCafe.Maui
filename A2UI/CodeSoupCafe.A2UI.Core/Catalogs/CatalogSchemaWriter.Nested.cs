namespace CodeSoupCafe.A2UI.Core.Catalogs;

using System.Text.Json.Nodes;

/// <summary>The nested decoder form: a container writes its children in place, so a decoder never matches one id to another.</summary>
public static partial class CatalogSchemaWriter
{
  /// <summary>The infix of a definition one or more levels down, such as CardIn1 and anyComponentIn2.</summary>
  public const string NestedLevelInfix = "In";

  private const string ChildType = "Child";
  private const string ChildListType = "ChildList";
  private const string TypeKeyword = "type";
  private const string ItemsKeyword = "items";
  private const string ArrayType = "array";
  private const string InPlaceChildNote = "The child component, written here in full.";
  private const string InPlaceChildrenNote = "The child components, each written here in full, top to bottom.";
  private const string NoComponentListMessage = "The decoder definitions have no anyComponent list.";

  /// <summary>The definitions with each Child or ChildList property written in place, down to <paramref name="depth"/> levels, with no cycle.</summary>
  public static JsonObject NestChildren(JsonObject decoderDefinitions, int depth)
  {
    ArgumentNullException.ThrowIfNull(decoderDefinitions);
    ArgumentOutOfRangeException.ThrowIfLessThan(depth, 1);

    var nested = (JsonObject)decoderDefinitions.DeepClone();
    var components = ComponentNamesOf(nested);
    var childProperties = ChildPropertiesOf(nested);
    var containers = components.Where(childProperties.ContainsKey).ToArray();
    if (containers.Length == 0)
      return nested;

    var leaves = components.Where(name => !childProperties.ContainsKey(name)).ToArray();
    var childList = nested[ChildListType] as JsonObject ?? [];

    // A container at the last level is left out, so a reader that inlines each reference ends.
    for (var level = 1; level <= depth; level++)
    {
      var levelContainers = level < depth ? containers.Select(name => LevelName(name, level)) : [];
      AddUnique(nested, LevelName(AnyComponentDefinition, level), new JsonObject { [AnyOfKeyword] = LocalReferences(leaves.Concat(levelContainers)) });
    }

    foreach (var name in containers)
    {
      var top = (JsonObject)nested[name]!;
      for (var level = depth - 1; level >= 1; level--)
        AddUnique(nested, LevelName(name, level), InPlace((JsonObject)top.DeepClone(), childProperties[name], level, childList));
      InPlace(top, childProperties[name], 0, childList);
    }

    // An id-only child type that nothing names now would only cost tokens.
    foreach (var unused in new[] { ChildType, ChildListType }.Where(type => !UsedNames(nested).Contains(type)).ToArray())
      nested.Remove(unused);
    return nested;
  }

  /// <summary>The properties of each component that name children: the ones its decoder form types as Child or ChildList.</summary>
  public static IReadOnlyDictionary<string, string[]> ChildPropertiesOf(JsonObject decoderDefinitions)
  {
    ArgumentNullException.ThrowIfNull(decoderDefinitions);
    return ComponentNamesOf(decoderDefinitions)
      .Select(name => (Name: name, Properties: (decoderDefinitions[name]?[PropertiesKeyword] as JsonObject ?? [])
        .Where(property => IsReferenceTo(property.Value, ChildType) || IsReferenceTo(property.Value, ChildListType))
        .Select(property => property.Key)
        .ToArray()))
      .Where(entry => entry.Properties.Length > 0)
      .ToDictionary(entry => entry.Name, entry => entry.Properties, StringComparer.Ordinal);
  }

  private static string LevelName(string name, int level) => $"{name}{NestedLevelInfix}{level}";

  private static string[] ComponentNamesOf(JsonObject definitions) =>
    (definitions[AnyComponentDefinition]?[AnyOfKeyword] as JsonArray ?? throw new InvalidOperationException(NoComponentListMessage))
      .Select(item => item?[ReferenceKeyword]?.GetValue<string>() ?? string.Empty)
      .Where(reference => reference.StartsWith(LocalDefinitionPrefix, StringComparison.Ordinal))
      .Select(reference => reference[LocalDefinitionPrefix.Length..])
      .ToArray();

  private static bool IsReferenceTo(JsonNode? schema, string typeName) =>
    schema is JsonObject jsonObject && jsonObject[ReferenceKeyword] is JsonValue reference && reference.TryGetValue<string>(out var target) && target == LocalDefinitionPrefix + typeName;

  // Each child property of one container at one level takes the components of the next level; the old note named an id, so it goes.
  private static JsonObject InPlace(JsonObject container, string[] childProperties, int level, JsonObject childList)
  {
    var properties = (JsonObject)container[PropertiesKeyword]!;
    var nextLevel = LocalDefinitionPrefix + LevelName(AnyComponentDefinition, level + 1);
    foreach (var name in childProperties)
    {
      if (IsReferenceTo(properties[name], ChildType))
      {
        properties[name] = new JsonObject { [DescriptionKeyword] = InPlaceChildNote, [ReferenceKeyword] = nextLevel };
        continue;
      }

      // The list form takes the components in place; the template form (a component id and a data path) stays as it is.
      var branches = new JsonArray { new JsonObject { [TypeKeyword] = ArrayType, [ItemsKeyword] = new JsonObject { [ReferenceKeyword] = nextLevel } } };
      foreach (var branch in (childList[AnyOfKeyword] as JsonArray ?? []).OfType<JsonObject>().Where(branch => branch[TypeKeyword]?.GetValue<string>() != ArrayType))
        branches.Add(branch.DeepClone());
      properties[name] = new JsonObject { [DescriptionKeyword] = InPlaceChildrenNote, [AnyOfKeyword] = branches };
    }

    return container;
  }
}
