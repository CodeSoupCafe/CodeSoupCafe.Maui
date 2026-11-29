using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.A2UI.Core.Surfaces;

namespace CodeSoupCafe.A2UI.Core.Tests;

public class ReadOnlySurfaceTests
{
  private const string SurfaceId = "shared";
  private const string Create = """{"version": "1.0", "createSurface": {"surfaceId": "shared", "dataModel": {"title": "Standup"}}}""";

  [Fact]
  public async Task IsReadOnly_RaisesReadOnlyChangedOncePerChange()
  {
    var (_, surface) = await CreateAsync();
    var changes = 0;
    surface.ReadOnlyChanged += (_, _) => changes++;

    surface.IsReadOnly = true;
    surface.IsReadOnly = true;
    surface.IsReadOnly = false;

    changes.Should().Be(2);
    surface.IsReadOnly.Should().BeFalse();
  }

  [Fact]
  public async Task NewSurface_IsEditable()
  {
    var (_, surface) = await CreateAsync();

    surface.IsReadOnly.Should().BeFalse();
  }

  [Fact]
  public async Task AgentData_StillAppliesOnAReadOnlySurface()
  {
    var (processor, surface) = await CreateAsync();
    surface.IsReadOnly = true;

    (await processor.ProcessJsonAsync("""{"version": "1.0", "updateDataModel": {"surfaceId": "shared", "path": "/title", "value": "Retro"}}""", CancellationToken.None)).Should().BeNull();

    surface.DataModel.Get("/title")!.GetValue<string>().Should().Be("Retro");
  }

  [Fact]
  public async Task Snapshot_LeavesOutReadOnly_SoARestoredSurfaceIsEditable()
  {
    var (_, surface) = await CreateAsync();
    var editableText = surface.ToSnapshot().ToJson();
    surface.IsReadOnly = true;

    var snapshot = surface.ToSnapshot().ToJson();
    var restored = new A2UIProcessor(FunctionRegistry.CreateBasic());
    await restored.ProcessJsonAsync(snapshot, CancellationToken.None);

    snapshot.Should().Be(editableText);
    restored.Surfaces.TryGet(SurfaceId, out var copy).Should().BeTrue();
    copy.IsReadOnly.Should().BeFalse();
  }

  [Fact]
  public void FunctionRegistry_MarksOnlyOpenUrlAsViewing()
  {
    var functions = FunctionRegistry.CreateBasic();

    functions.IsViewing(A2UIConstants.BasicCatalogId, "openUrl").Should().BeTrue();
    functions.IsViewing(A2UIConstants.BasicCatalogId, "formatString").Should().BeFalse();
    functions.IsViewing(A2UIConstants.BasicCatalogId, "missing").Should().BeFalse();
    functions.TryGet(A2UIConstants.BasicCatalogId, "openUrl", out var openUrl).Should().BeTrue();
    openUrl.Should().BeOfType<OpenUrlFunction>();
  }

  [Fact]
  public void FunctionRegistry_KeepsTheViewingFlagOfAnAppRegistration()
  {
    var functions = new FunctionRegistry().Register("app/1.0", new OpenUrlFunction(null), isViewing: true);

    functions.IsViewing("app/1.0", "openUrl").Should().BeTrue();
    functions.IsViewing(A2UIConstants.BasicCatalogId, "openUrl").Should().BeFalse();
  }

  [Theory]
  [InlineData("""{"functionCall": {"@call": "openUrl", "args": {"url": "https://example.com"}}}""", true)]
  [InlineData("""{"functionCall": {"@call": "openUrl", "catalogId": "https://a2ui.org/specification/v1_0/catalogs/basic/catalog.json","args": {"url": "https://example.com"}}}""", true)]
  [InlineData("""{"functionCall": {"@call": "openUrl", "catalogId": "other/1.0", "args": {"url": "https://example.com"}}}""", false)]
  [InlineData("""{"functionCall": {"@call": "formatString", "args": {"value": "x"}}}""", false)]
  [InlineData("""{"functionCall": {"@call": "bookRoom"}}""", false)]
  [InlineData("""{"event": {"name": "openUrl"}}""", false)]
  public async Task IsViewing_IsTrueOnlyForAViewingFunctionCall(string actionJson, bool isViewing)
  {
    var (processor, surface) = await CreateAsync();

    processor.Actions.IsViewing(surface, (JsonObject)JsonNode.Parse(actionJson)!).Should().Be(isViewing);
  }

  private static async Task<(A2UIProcessor Processor, Surface Surface)> CreateAsync()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    (await processor.ProcessJsonAsync(Create, CancellationToken.None)).Should().BeNull();
    processor.Surfaces.TryGet(SurfaceId, out var surface).Should().BeTrue();
    return (processor, surface);
  }
}
