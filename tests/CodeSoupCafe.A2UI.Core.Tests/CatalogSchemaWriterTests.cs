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

  private static CatalogContent BasicContent() =>
    new(
      A2UIConstants.BasicCatalogId,
      BasicCatalogDocument.ComponentNames.ToDictionary(name => name, BasicCatalogDocument.ComponentDefinition),
      FunctionRegistry.CreateBasic().Registered.Select(entry => entry.Function).ToArray());
}
