using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Catalogs;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;

namespace CodeSoupCafe.A2UI.Core.Tests;

public class CatalogSchemaWriterTests
{
  [Fact]
  public void BasicRegistrations_WriteTheOfficialBasicCatalog()
  {
    var official = BasicCatalogDocument.Definition;

    var written = CatalogSchemaWriter.Write(BasicContent());

    JsonNode.DeepEquals(written["components"], official["components"]).Should().BeTrue();
    var functions = (JsonObject)written["functions"]!;
    foreach (var (name, definition) in functions)
    {
      var copy = (JsonObject)definition!.DeepClone();
      copy.Remove("allowedCallers").Should().BeTrue();
      JsonNode.DeepEquals(copy, official["functions"]![name]).Should().BeTrue($"'{name}' is written as the catalog defines it");
    }

    functions.Count.Should().Be(14);
    written["$defs"]!.AsObject().Select(entry => entry.Key).Should().BeEquivalentTo(["anyComponent", "anyFunction", "Weight"]);
    written["$defs"]!["anyComponent"]!["oneOf"]!.AsArray().Should().HaveCount(18);
    written["catalogId"]!.GetValue<string>().Should().Be(A2UIConstants.BasicCatalogId);
  }

  [Fact]
  public void OtherCatalogId_PointsBasicSchemasAtTheAbsoluteCommonTypes()
  {
    var content = BasicContent() with { CatalogId = "https://example.com/catalogs/app.json" };

    var json = CatalogSchemaWriter.Write(content)["components"]!.ToJsonString();

    json.Should().NotContain("\"common_types.json#");
    json.Should().Contain($"\"{A2UIConstants.CommonTypesSchemaId}#/$defs/DynamicString\"");
  }

  [Fact]
  public void UnknownLocalDefinition_FailsLoudly()
  {
    var content = new CatalogContent("app", new Dictionary<string, JsonObject> { ["Chart"] = new() { ["$ref"] = "#/$defs/Missing" } }, []);

    var write = () => CatalogSchemaWriter.Write(content);

    write.Should().Throw<InvalidOperationException>().WithMessage("*#/$defs/Missing*");
  }

  [Fact]
  public void Capabilities_ListCatalogsAndAddInlineOnesOnlyWhenGiven()
  {
    var plain = RendererCapabilities.Build([A2UIConstants.BasicCatalogId, A2UIConstants.BasicCatalogId]);
    var inline = RendererCapabilities.Build(["app"], [new JsonObject { ["catalogId"] = "app" }]);

    JsonNode.DeepEquals(plain, JsonNode.Parse($$$"""{"1.0": {"supportedCatalogIds": ["{{{A2UIConstants.BasicCatalogId}}}"]}}""")).Should().BeTrue();
    inline["1.0"]!["inlineCatalogs"]![0]!["catalogId"]!.GetValue<string>().Should().Be("app");
  }

  [Fact]
  public void CommonTypes_LoadAsPublished()
  {
    CommonTypesDocument.TypeNames.Should().HaveCount(21).And.Contain(["DynamicString", "ChildList", "Action", "FunctionCall"]);
  }

  [Fact]
  public void DecoderDefinitions_AreSelfContained_AndEveryReferenceResolves()
  {
    var definitions = CatalogSchemaWriter.WriteDecoderDefinitions([BasicContent()]);

    var json = definitions.ToJsonString();
    json.Should().NotContain("common_types.json").And.NotContain("catalog.json").And.NotContain("#/components/").And.NotContain("#/functions/");
    foreach (var reference in References(definitions))
    {
      reference.Should().StartWith("#/$defs/");
      definitions.ContainsKey(reference["#/$defs/".Length..]).Should().BeTrue($"'{reference}' resolves");
    }
  }

  [Fact]
  public void DecoderDefinitions_CloseEachComponent_SoADecoderWritesNoKeyItDoesNotTake()
  {
    var definitions = CatalogSchemaWriter.WriteDecoderDefinitions([BasicContent()]);

    foreach (var name in BasicCatalogDocument.ComponentNames)
      definitions[name]!["additionalProperties"]!.GetValue<bool>().Should().BeFalse($"'{name}' lists every key it takes");
    definitions["Button"]!["properties"]!.AsObject().ContainsKey("@checks").Should().BeTrue("a merged member's keys stay allowed");
  }

  [Fact]
  public void DecoderAndBaseDefinitions_HaveNoOneOf_BecauseLLGuidanceRejectsIt()
  {
    var detail = CatalogSchemaWriter.WriteDecoderDefinitions([BasicContent()]).ToJsonString();
    var baseForm = CatalogSchemaWriter.WriteBaseDefinitions([BasicContent()]).ToJsonString();

    detail.Should().NotContain("\"oneOf\"").And.Contain("\"anyOf\"");
    baseForm.Should().NotContain("\"oneOf\"");
  }

  [Fact]
  public void DecoderDefinitions_ListEveryComponentAndRendererFunction()
  {
    var definitions = CatalogSchemaWriter.WriteDecoderDefinitions([BasicContent()]);

    definitions["anyComponent"]!["anyOf"]!.AsArray().Should().HaveCount(18);
    definitions["anyFunction"]!["anyOf"]!.AsArray().Should().HaveCount(14);
    definitions["anyComponent"]!.AsObject().ContainsKey("discriminator").Should().BeFalse();
  }

  [Fact]
  public void DecoderDefinitions_GiveEachComponentItsIdFirst_AndKeepItsRules()
  {
    var definitions = CatalogSchemaWriter.WriteDecoderDefinitions([BasicContent()]);

    var text = definitions["Text"]!.AsObject();
    text["properties"]!.AsObject().Select(entry => entry.Key).Take(2).Should().Equal("id", "@accessibility");
    text["required"]!.AsArray().Select(item => item!.GetValue<string>()).Should().Equal("id", "component", "text");
    var button = definitions["Button"]!.AsObject();
    button.ContainsKey("allOf").Should().BeFalse("the Checkable member and the Button member merge into one object");
    button["properties"]!.AsObject().Select(entry => entry.Key).Should().StartWith(["id", "@accessibility"]).And.Contain(["@checks", "component", "child", "action"]);
    button["properties"]!["component"]!["const"]!.GetValue<string>().Should().Be("Button");
    button["required"]!.AsArray().Select(item => item!.GetValue<string>()).First().Should().Be("id");
    definitions.ToJsonString().Should().NotContain("\"allOf\"");
  }

  [Fact]
  public void DecoderDefinitions_WriteFunctionCallAsAnAnyOf_AndDropWhatDecodersCannotFollow()
  {
    var definitions = CatalogSchemaWriter.WriteDecoderDefinitions([BasicContent()]);

    var functionCall = definitions["FunctionCall"]!.AsObject();
    functionCall.ContainsKey("allOf").Should().BeFalse();
    functionCall["anyOf"]!.AsArray().Select(item => item!["$ref"]!.GetValue<string>()).Should().Equal("#/$defs/anyFunction", "#/$defs/IndexSystemFunction");
    var json = definitions.ToJsonString();
    foreach (var keyword in new[] { "unevaluatedProperties", "propertyNames", "discriminator", "returnType", "allowedCallers", "\"if\"", "\"then\"" })
      json.Should().NotContain(keyword.StartsWith('"') ? keyword : $"\"{keyword}\"");
    definitions["formatString"]!["properties"]!["args"]!["additionalProperties"]!.GetValue<bool>().Should().BeFalse();
    definitions["formatDate"]!["properties"]!["args"]!["properties"]!.AsObject().ContainsKey("format").Should().BeTrue("a property named like a keyword stays");
  }

  [Fact]
  public void DecoderDefinitions_HaveNoReferenceCycle_BecauseArgumentsTakeNoFurtherCall()
  {
    var definitions = CatalogSchemaWriter.WriteDecoderDefinitions([BasicContent()]);

    var edges = definitions.ToDictionary(entry => entry.Key, entry => References(entry.Value).Select(reference => reference["#/$defs/".Length..]).Distinct().ToArray());
    var finished = new HashSet<string>();
    var path = new HashSet<string>();
    bool HasCycle(string name)
    {
      if (finished.Contains(name))
        return false;
      if (!path.Add(name))
        return true;
      var found = edges[name].Any(HasCycle);
      path.Remove(name);
      finished.Add(name);
      return found;
    }

    edges.Keys.Where(HasCycle).Should().BeEmpty();
    definitions["DynamicStringArgument"]!["anyOf"]!.AsArray().Select(item => item!.ToJsonString()).Should().NotContain(json => json.Contains("FunctionCall"));
    definitions["DynamicString"]!["anyOf"]!.AsArray().Select(item => item!.ToJsonString()).Should().Contain(json => json.Contains("FunctionCall"), "a component property still takes a call");
  }

  [Fact]
  public void BaseDefinitions_KeepOnlyTheRequiredProperties_WithNoNotesAndNoFunctions()
  {
    var definitions = CatalogSchemaWriter.WriteBaseDefinitions([BasicContent()]);

    definitions["Text"]!["properties"]!.AsObject().Select(entry => entry.Key).Should().Equal("id", "component", "text");
    definitions["Button"]!["properties"]!.AsObject().Select(entry => entry.Key).Should().Equal("id", "component", "child", "action");
    definitions.ContainsKey("anyFunction").Should().BeFalse();
    definitions["FunctionCall"]!["anyOf"]!.AsArray().Should().ContainSingle();
    definitions["Text"]!["properties"]!["text"]!["$ref"]!.GetValue<string>().Should().Be("#/$defs/DynamicStringArgument");
    definitions.ToJsonString().Should().NotContain("\"description\"").And.NotContain("common_types.json");
    definitions["anyComponent"]!["anyOf"]!.AsArray().Should().HaveCount(18);
  }

  [Fact]
  public void BaseDefinitions_AreMuchSmallerThanTheDetail()
  {
    var full = CatalogSchemaWriter.WriteDecoderDefinitions([BasicContent()]).ToJsonString().Length;
    var baseForm = CatalogSchemaWriter.WriteBaseDefinitions([BasicContent()]).ToJsonString().Length;

    baseForm.Should().BeLessThan(full / 3);
  }

  [Fact]
  public void DecoderDefinitions_LeaveOutAgentOnlyFunctions()
  {
    var content = BasicContent() with { Functions = [.. BasicContent().Functions, new AgentOnlyFunction()] };

    var definitions = CatalogSchemaWriter.WriteDecoderDefinitions([content]);

    definitions.ContainsKey(AgentOnlyFunction.FunctionName).Should().BeFalse();
  }

  [Fact]
  public void DecoderDefinitions_FailLoudlyOnANameUsedTwice()
  {
    var app = new CatalogContent("app", new Dictionary<string, JsonObject> { ["Text"] = BasicCatalogDocument.ComponentDefinition("Text") }, []);

    var write = () => CatalogSchemaWriter.WriteDecoderDefinitions([BasicContent(), app]);

    write.Should().Throw<InvalidOperationException>().WithMessage("*'Text'*");
  }

  [Fact]
  public void NestChildren_WritesEachChildInPlace_ToTheDepth_WithNoCycleAndNoDanglingReference()
  {
    var nested = CatalogSchemaWriter.NestChildren(CatalogSchemaWriter.WriteDecoderDefinitions([BasicContent()]), depth: 2);

    var columnChildren = nested["Column"]!["properties"]!["children"]!["anyOf"]!.AsArray();
    columnChildren[0]!["items"]!["$ref"]!.GetValue<string>().Should().Be("#/$defs/anyComponentIn1");
    nested["ColumnIn1"]!["properties"]!["children"]!["anyOf"]![0]!["items"]!["$ref"]!.GetValue<string>().Should().Be("#/$defs/anyComponentIn2");
    nested["Button"]!["properties"]!["child"]!["$ref"]!.GetValue<string>().Should().Be("#/$defs/anyComponentIn1", "a single child is written in place too");
    columnChildren.Should().HaveCount(2, "the template form (an id and a data path) stays");
    var lastLevel = nested["anyComponentIn2"]!["anyOf"]!.AsArray().Select(item => item!["$ref"]!.GetValue<string>()).ToArray();
    lastLevel.Should().Contain("#/$defs/Text").And.NotContain(reference => reference.EndsWith("In2", StringComparison.Ordinal) || reference == "#/$defs/Column");
    nested.ContainsKey("ColumnIn2").Should().BeFalse("a container at the last level is left out");
    nested.ContainsKey("ChildList").Should().BeFalse("no property takes an id-only child list now");
    nested.ContainsKey("Child").Should().BeTrue("a Tabs entry still names its child by id; only a component's own child properties go in place");
    foreach (var reference in References(nested))
      nested.ContainsKey(reference["#/$defs/".Length..]).Should().BeTrue($"'{reference}' resolves");
    nested.ToJsonString().Should().NotContain("\"oneOf\"");
  }

  [Fact]
  public void Flatten_TurnsEachChildWrittenInPlaceIntoItsOwnItem_AndTheParentKeepsItsId()
  {
    var definitions = CatalogSchemaWriter.WriteDecoderDefinitions([BasicContent()]);
    var items = JsonNode.Parse("""
      [{"id": "root", "component": "Card", "child": {"id": "list", "component": "Column", "children": [
         {"id": "seat", "component": "Text", "text": "Seat H7"},
         {"id": "go", "component": "Button", "child": {"id": "go_label", "component": "Text", "text": "Go"}, "action": {"event": {"name": "go"}}},
         "kept"]}},
       {"id": "kept", "component": "Text", "text": "An item named by id"}]
      """)!.AsArray().Select(item => item!.AsObject());

    var result = NestedComponents.Flatten(items, CatalogSchemaWriter.ChildPropertiesOf(definitions));
    var flat = result.Items;

    result.Errors.Should().BeEmpty();
    flat.Select(item => item["id"]!.GetValue<string>()).Should().Equal("root", "list", "seat", "go", "go_label", "kept");
    flat[0]["child"]!.GetValue<string>().Should().Be("list");
    flat[1]["children"]!.AsArray().Select(item => item!.GetValue<string>()).Should().Equal("seat", "go", "kept");
    flat[3]["child"]!.GetValue<string>().Should().Be("go_label");
    flat[3]["action"]!["event"]!["name"]!.GetValue<string>().Should().Be("go", "a property that is not a child stays as written");
  }

  [Fact]
  public void Flatten_ReportsAChildWithNoIdAndAnIdUsedTwice_AndLeavesThemOut()
  {
    var definitions = CatalogSchemaWriter.WriteDecoderDefinitions([BasicContent()]);
    var items = JsonNode.Parse("""
      [{"id": "root", "component": "Column", "children": [
         {"id": "title", "component": "Text", "text": "One"},
         {"id": "", "component": "Text", "text": "No id"},
         {"id": "title", "component": "Text", "text": "Two"}]}]
      """)!.AsArray().Select(item => item!.AsObject());

    var result = NestedComponents.Flatten(items, CatalogSchemaWriter.ChildPropertiesOf(definitions));

    result.Items.Select(item => item["id"]!.GetValue<string>()).Should().Equal("root", "title");
    result.Items[0]["children"]!.AsArray().Select(item => item!.GetValue<string>()).Should().Equal("title");
    result.Errors.Select(error => error.ComponentId).Should().Equal("root", "title");
    result.Errors[0].Detail.Should().Contain("has no id");
    result.Errors[1].Detail.Should().Contain("used two times");
  }

  private static IEnumerable<string> References(JsonNode? node) => node switch
  {
    JsonObject jsonObject => jsonObject.SelectMany(entry => entry.Key == "$ref" && entry.Value is JsonValue value ? [value.GetValue<string>()] : References(entry.Value)),
    JsonArray jsonArray => jsonArray.SelectMany(References),
    _ => [],
  };

  private sealed class AgentOnlyFunction : IRendererFunction
  {
    public const string FunctionName = "agentZoom";

    public string Name => FunctionName;

    public FunctionCallers AllowedCallers => FunctionCallers.Agent;

    public bool RequiresUserActivation => false;

    public JsonObject Definition => new() { ["type"] = "object", ["properties"] = new JsonObject { ["@call"] = new JsonObject { ["const"] = FunctionName } } };

    public JsonNode? Invoke(FunctionInvocation invocation) => null;
  }

  private static CatalogContent BasicContent() =>
    new(
      A2UIConstants.BasicCatalogId,
      BasicCatalogDocument.ComponentNames.ToDictionary(name => name, BasicCatalogDocument.ComponentDefinition),
      FunctionRegistry.CreateBasic().Registered.Select(entry => entry.Function).ToArray());
}
