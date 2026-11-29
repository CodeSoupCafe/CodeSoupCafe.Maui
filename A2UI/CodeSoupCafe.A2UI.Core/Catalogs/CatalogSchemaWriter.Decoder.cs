namespace CodeSoupCafe.A2UI.Core.Catalogs;

using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.A2UI.Core.Surfaces;

/// <summary>The decoder form: one self-contained $defs map that a constrained decoder (LLGuidance, llama.cpp GBNF) and a schema reader follow.</summary>
public static partial class CatalogSchemaWriter
{
  public const string ComponentIdType = "ComponentId";
  public const string AccessibilityType = "AccessibilityAttributes";
  public const string AccessibilityProperty = "@accessibility";
  public const string FunctionCallType = "FunctionCall";
  public const string IndexSystemFunctionType = "IndexSystemFunction";
  private const string LocalDefinitionPrefix = "#/$defs/";
  private const string CommonTypesFileReference = "common_types.json#";
  private const string CatalogFileReference = "catalog.json#";
  private const string ReferenceKeyword = "$ref";
  private const string AllOfKeyword = "allOf";
  private const string OneOfKeyword = "oneOf";
  private const string PropertiesKeyword = "properties";
  private const string RequiredKeyword = "required";
  private const string DescriptionKeyword = "description";
  private const string UnevaluatedPropertiesKeyword = "unevaluatedProperties";
  private const string AdditionalPropertiesKeyword = "additionalProperties";
  private const string AnyOfKeyword = "anyOf";

  /// <summary>The name suffix of a dynamic type's argument form: a literal or a binding, with no further function call.</summary>
  public const string ArgumentSuffix = "Argument";

  // The common types that can hold a function call, and so start a cycle through the function arguments.
  private static readonly HashSet<string> DynamicTypes = new(StringComparer.Ordinal)
  {
    "DynamicValue", "DynamicString", "DynamicNumber", "DynamicBoolean", "DynamicStringList",
  };

  // Keywords decoders do not take; the processor still checks what they meant.
  private static readonly HashSet<string> DecoderDroppedKeywords = new(StringComparer.Ordinal)
  {
    "not", "propertyNames", "if", "then", "else", "discriminator", "returnType", "requiresUserActivation", "allowedCallers", "allowedParents",
  };

  // Keywords whose value is data, not a schema, so nothing inside them is a keyword.
  private static readonly HashSet<string> LiteralKeywords = new(StringComparer.Ordinal)
  {
    "const", "default", "examples", "enum",
  };

  // Keywords whose value is a map of name to schema; the names are not keywords.
  private static readonly HashSet<string> SchemaMapKeywords = new(StringComparer.Ordinal)
  {
    PropertiesKeyword, "patternProperties", "$defs", "dependentSchemas",
  };

  /// <summary>The components and renderer-callable functions of the catalogs as one $defs map with no cycle, each component with its id; a name used twice fails loudly.</summary>
  public static JsonObject WriteDecoderDefinitions(IReadOnlyList<CatalogContent> catalogs)
  {
    ArgumentNullException.ThrowIfNull(catalogs);
    return Write(catalogs, schema => Closed(WithComponentCommon(DecoderForm(schema), withAccessibility: true)));
  }

  // Every key the component takes is in its one merged object, so a decoder may write no other key.
  private static JsonObject Closed(JsonObject component)
  {
    if (component.ContainsKey(ReferenceKeyword) || component.ContainsKey(AnyOfKeyword) || component[AdditionalPropertiesKeyword] is { } open && open.GetValueKind() != System.Text.Json.JsonValueKind.False)
      throw new InvalidOperationException("A component's decoder form is not one plain object schema, so it cannot be closed to its own properties.");

    component[AdditionalPropertiesKeyword] = false;
    return component;
  }

  /// <summary>The base form: each component with its name and required properties only, no notes and no functions, so a property takes a literal or a binding.</summary>
  public static JsonObject WriteBaseDefinitions(IReadOnlyList<CatalogContent> catalogs)
  {
    ArgumentNullException.ThrowIfNull(catalogs);
    var definitions = Write(catalogs.Select(catalog => catalog with { Functions = [] }).ToArray(), schema => WithComponentCommon(BaseForm(schema), withAccessibility: false));
    RemoveNotes(definitions);
    return definitions;
  }

  private static JsonObject Write(IReadOnlyList<CatalogContent> catalogs, Func<JsonObject, JsonObject> componentForm)
  {
    var definitions = new JsonObject();
    var componentNames = new List<string>();
    foreach (var (name, schema) in catalogs.SelectMany(catalog => catalog.Components).OrderBy(entry => entry.Key, StringComparer.Ordinal))
    {
      AddUnique(definitions, name, componentForm(schema));
      componentNames.Add(name);
    }

    var functionNames = new List<string>();
    var callable = catalogs.SelectMany(catalog => catalog.Functions)
      .Where(function => function.AllowedCallers.HasFlag(FunctionCallers.Renderer))
      .OrderBy(function => function.Name, StringComparer.Ordinal);
    foreach (var function in callable)
    {
      AddUnique(definitions, function.Name, ArgumentForm(DecoderForm(function.Definition)));
      functionNames.Add(function.Name);
    }

    if (componentNames.Count == 0)
      throw new InvalidOperationException("The catalogs register no component, so there is no decoder schema to write.");

    AddUnique(definitions, AnyComponentDefinition, new JsonObject { [AnyOfKeyword] = LocalReferences(componentNames) });
    var functionCallBranches = new List<string> { IndexSystemFunctionType };
    if (functionNames.Count > 0)
    {
      AddUnique(definitions, AnyFunctionDefinition, new JsonObject { [AnyOfKeyword] = LocalReferences(functionNames) });
      functionCallBranches.Insert(0, AnyFunctionDefinition);
    }

    // The decoder form of the common type FunctionCall, so the used-type pass does not add the official allOf form.
    definitions[FunctionCallType] = new JsonObject
    {
      [DescriptionKeyword] = CommonTypesDocument.TypeDefinition(FunctionCallType)[DescriptionKeyword]?.DeepClone(),
      [AnyOfKeyword] = LocalReferences(functionCallBranches),
    };
    AddUsedDefinitions(definitions);
    return definitions;
  }

  // The schema with every reference local, the decoder-dropped keywords gone, oneOf as anyOf, unevaluatedProperties as additionalProperties, and every allOf merged into one schema.
  private static JsonObject DecoderForm(JsonObject schema)
  {
    var copy = (JsonObject)schema.DeepClone();
    Normalize(copy);
    FlattenAllOf(copy);
    return copy;
  }

  // The decoder form with only the required properties left, each dynamic value as a literal or a binding.
  private static JsonObject BaseForm(JsonObject schema)
  {
    var component = DecoderForm(schema);
    var required = (component[RequiredKeyword] as JsonArray ?? []).OfType<JsonValue>().Select(item => item.GetValue<string>()).ToHashSet(StringComparer.Ordinal);
    if (component[PropertiesKeyword] is JsonObject properties)
    {
      foreach (var name in properties.Select(entry => entry.Key).Where(name => !required.Contains(name)).ToArray())
        properties.Remove(name);
    }

    return ArgumentForm(component);
  }

  // Every note at a keyword position goes; a property named like a note stays.
  private static void RemoveNotes(JsonObject schema)
  {
    foreach (var key in schema.Select(entry => entry.Key).ToArray())
    {
      var value = schema[key];
      if (key is DescriptionKeyword or "title")
        schema.Remove(key);
      else if (LiteralKeywords.Contains(key))
        continue;
      else if (SchemaMapKeywords.Contains(key) && value is JsonObject map)
        foreach (var member in map.Select(entry => entry.Value).OfType<JsonObject>())
          RemoveNotes(member);
      else if (value is JsonObject child)
        RemoveNotes(child);
      else if (value is JsonArray items)
        foreach (var item in items.OfType<JsonObject>())
          RemoveNotes(item);
    }
  }

  // Readers take allOf with one schema only, and llama.cpp merges only anyOf inside it, so the members become one object schema.
  private static void FlattenAllOf(JsonNode node)
  {
    switch (node)
    {
      case JsonObject jsonObject:
        foreach (var child in jsonObject.Select(entry => entry.Value).OfType<JsonNode>().ToArray())
          FlattenAllOf(child);
        if (jsonObject[AllOfKeyword] is not JsonArray allOf)
          return;

        jsonObject.Remove(AllOfKeyword);
        var members = allOf.OfType<JsonObject>().ToList();
        var merges = members.Count > 1;
        foreach (var member in members)
          MergeInto(jsonObject, merges ? ObjectMember(member) : member, merges);
        break;
      case JsonArray jsonArray:
        foreach (var item in jsonArray.OfType<JsonNode>())
          FlattenAllOf(item);
        break;
    }
  }

  // A member that only names an object type (Checkable) brings that type's properties; any other member stays as it is.
  private static JsonObject ObjectMember(JsonObject member)
  {
    if (member[ReferenceKeyword] is not JsonValue reference || !reference.TryGetValue<string>(out var target) || !target.StartsWith(LocalDefinitionPrefix, StringComparison.Ordinal))
      return member;

    var name = target[LocalDefinitionPrefix.Length..];
    var definition = CommonTypesDocument.TypeNames.Contains(name, StringComparer.Ordinal)
      ? CommonTypesDocument.TypeDefinition(name)
      : BasicCatalogDocument.Definition[DefinitionsProperty]?[name] as JsonObject;
    return definition is not null && definition.ContainsKey(PropertiesKeyword) ? DecoderForm(definition) : member;
  }

  // Properties and required lists join; the first value of any other keyword wins. A second $ref or anyOf cannot join and fails loudly.
  private static void MergeInto(JsonObject target, JsonObject member, bool merges)
  {
    foreach (var (key, value) in member.ToArray())
    {
      if (key == PropertiesKeyword && value is JsonObject properties)
      {
        var joined = target[PropertiesKeyword] as JsonObject ?? [];
        foreach (var (name, property) in properties.ToArray())
        {
          if (!joined.ContainsKey(name))
            joined[name] = property?.DeepClone();
        }

        target[PropertiesKeyword] = joined;
      }
      else if (key == RequiredKeyword && value is JsonArray required)
      {
        var joined = target[RequiredKeyword] as JsonArray ?? [];
        foreach (var name in required.OfType<JsonValue>().Select(item => item.GetValue<string>()))
        {
          if (!joined.OfType<JsonValue>().Any(item => item.GetValue<string>() == name))
            joined.Add(name);
        }

        target[RequiredKeyword] = joined;
      }
      else if (merges && key is AdditionalPropertiesKeyword or DescriptionKeyword)
      {
        // A closed member would forbid the other members' properties, and a member's note describes that member only.
      }
      else if (!target.ContainsKey(key))
      {
        target[key] = value?.DeepClone();
      }
      else if (key is ReferenceKeyword or OneOfKeyword or AnyOfKeyword)
      {
        throw new InvalidOperationException($"Two allOf members both set '{key}', so the decoder form cannot merge them into one schema.");
      }
    }
  }

  private static void Normalize(JsonObject schema)
  {
    foreach (var key in schema.Select(entry => entry.Key).ToArray())
    {
      if (DecoderDroppedKeywords.Contains(key))
      {
        schema.Remove(key);
        continue;
      }

      var value = schema[key];
      if (LiteralKeywords.Contains(key))
      {
        continue;
      }

      if (key == ReferenceKeyword && value is JsonValue reference && reference.TryGetValue<string>(out var target))
      {
        schema[key] = LocalReference(target);
      }
      else if (key == UnevaluatedPropertiesKeyword)
      {
        schema.Remove(key);
        if (!schema.ContainsKey(AdditionalPropertiesKeyword))
          schema[AdditionalPropertiesKeyword] = value;
        if (value is JsonObject unevaluated)
          Normalize(unevaluated);
      }
      else if (SchemaMapKeywords.Contains(key) && value is JsonObject map)
      {
        foreach (var member in map.Select(entry => entry.Value).OfType<JsonObject>())
          Normalize(member);
      }
      else if (value is JsonObject child)
      {
        Normalize(child);
      }
      else if (value is JsonArray items)
      {
        foreach (var item in items.OfType<JsonObject>())
          Normalize(item);
        if (key == AllOfKeyword)
          RemoveEmptyMembers(items);
        else if (key == OneOfKeyword)
          RenameOneOf(schema, items);
      }
    }
  }

  // LLGuidance takes no oneOf. The A2UI branches never overlap (a const name, a type, a path or a call), so anyOf decodes the same values.
  private static void RenameOneOf(JsonObject schema, JsonArray branches)
  {
    if (schema.ContainsKey(AnyOfKeyword))
      throw new InvalidOperationException("A schema has both oneOf and anyOf, so the decoder form cannot write its oneOf as anyOf.");

    schema.Remove(OneOfKeyword);
    schema[AnyOfKeyword] = branches;
  }

  // A member left with no rule (an if/then pair) would only cost decoder states.
  private static void RemoveEmptyMembers(JsonArray members)
  {
    foreach (var member in members.OfType<JsonObject>().Where(member => member.All(entry => entry.Key == DescriptionKeyword)).ToArray())
      members.Remove(member);
  }

  private static string LocalReference(string target)
  {
    var hash = target.IndexOf('#', StringComparison.Ordinal);
    var file = hash < 0 ? target : target[..(hash + 1)];
    var isCommonTypes = file == CommonTypesFileReference || file == A2UIConstants.CommonTypesSchemaId + "#";
    var local = isCommonTypes || file == CatalogFileReference ? "#" + target[(hash + 1)..] : target;
    return local.StartsWith(LocalDefinitionPrefix, StringComparison.Ordinal)
      ? local
      : throw new InvalidOperationException($"The reference '{target}' does not point at a definition, so the decoder form cannot hold it.");
  }

  // id first, so a decoder writes it first. The decoder form has no allOf left, so every component is one object schema.
  private static JsonObject WithComponentCommon(JsonObject component, bool withAccessibility)
  {
    if (component[PropertiesKeyword] is not JsonObject properties)
      throw new InvalidOperationException("A component schema has no properties, so the decoder form cannot give it an id.");

    var ordered = new JsonObject { [ComponentNode.IdProperty] = new JsonObject { [ReferenceKeyword] = LocalDefinitionPrefix + ComponentIdType } };
    if (withAccessibility)
      ordered[AccessibilityProperty] = new JsonObject { [ReferenceKeyword] = LocalDefinitionPrefix + AccessibilityType };
    foreach (var (name, property) in properties.ToArray())
    {
      properties.Remove(name);
      if (!ordered.ContainsKey(name))
        ordered[name] = property;
    }

    component[PropertiesKeyword] = ordered;
    var required = component[RequiredKeyword] as JsonArray ?? [];
    if (!required.Any(item => item?.GetValue<string>() == ComponentNode.IdProperty))
      required.Insert(0, ComponentNode.IdProperty);
    component[RequiredKeyword] = required;
    return component;
  }

  // Adds every common type and shared basic definition the map uses, and the ones those use, until nothing new is named.
  private static void AddUsedDefinitions(JsonObject definitions)
  {
    var shared = BasicCatalogDocument.Definition[DefinitionsProperty] as JsonObject ?? [];
    var commonTypes = CommonTypesDocument.TypeNames.ToHashSet(StringComparer.Ordinal);
    var pending = new Queue<string>(UsedNames(definitions));
    while (pending.TryDequeue(out var name))
    {
      if (definitions.ContainsKey(name))
        continue;

      var argumentOf = name.EndsWith(ArgumentSuffix, StringComparison.Ordinal) ? name[..^ArgumentSuffix.Length] : null;
      var definition = argumentOf is not null && DynamicTypes.Contains(argumentOf)
        ? ArgumentForm(DecoderForm(CommonTypesDocument.TypeDefinition(argumentOf)))
        : name == IndexSystemFunctionType
          ? ArgumentForm(DecoderForm(CommonTypesDocument.TypeDefinition(name)))
          : commonTypes.Contains(name)
            ? DecoderForm(CommonTypesDocument.TypeDefinition(name))
            : shared[name] is JsonObject basic
              ? DecoderForm(basic)
              : throw new InvalidOperationException($"A decoder definition uses '#/$defs/{name}', which neither the catalogs, the common types, nor the basic catalog defines.");
      definitions[name] = definition;
      foreach (var used in UsedNames(definition))
        pending.Enqueue(used);
    }
  }

  // A function's arguments: each dynamic type becomes its argument form, and a FunctionCall branch goes. Nested calls stay possible in formatString text.
  private static JsonObject ArgumentForm(JsonObject definition)
  {
    RewriteArguments(definition);
    return definition;
  }

  private static void RewriteArguments(JsonNode node)
  {
    switch (node)
    {
      case JsonObject jsonObject:
        foreach (var key in jsonObject.Select(entry => entry.Key).ToArray())
        {
          var value = jsonObject[key];
          if (key == ReferenceKeyword && value is JsonValue reference && reference.TryGetValue<string>(out var target)
              && target.StartsWith(LocalDefinitionPrefix, StringComparison.Ordinal) && DynamicTypes.Contains(target[LocalDefinitionPrefix.Length..]))
          {
            jsonObject[key] = target + ArgumentSuffix;
          }
          else if (value is JsonArray branches && key is OneOfKeyword or AnyOfKeyword)
          {
            foreach (var call in branches.OfType<JsonObject>().Where(IsFunctionCallReference).ToArray())
              branches.Remove(call);
            foreach (var branch in branches.OfType<JsonNode>())
              RewriteArguments(branch);
          }
          else if (value is not null)
          {
            RewriteArguments(value);
          }
        }
        break;
      case JsonArray jsonArray:
        foreach (var item in jsonArray.OfType<JsonNode>())
          RewriteArguments(item);
        break;
    }
  }

  private static bool IsFunctionCallReference(JsonObject schema) =>
    schema[ReferenceKeyword] is JsonValue reference && reference.TryGetValue<string>(out var target) && target == LocalDefinitionPrefix + FunctionCallType;

  private static IEnumerable<string> UsedNames(JsonNode node) =>
    LocalDefinitionReference().Matches(node.ToJsonString()).Select(match => match.Groups[1].Value).Distinct(StringComparer.Ordinal);

  private static void AddUnique(JsonObject definitions, string name, JsonObject definition)
  {
    if (definitions.ContainsKey(name) || CommonTypesDocument.TypeNames.Contains(name, StringComparer.Ordinal))
      throw new InvalidOperationException($"Two decoder definitions are named '{name}'. Each component, function, and common type needs its own name.");
    definitions[name] = definition;
  }

  private static JsonArray LocalReferences(IEnumerable<string> names) =>
    new(names.Select(name => (JsonNode?)new JsonObject { [ReferenceKeyword] = LocalDefinitionPrefix + name }).ToArray());
}
