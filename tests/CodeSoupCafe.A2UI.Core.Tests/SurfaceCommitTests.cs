using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Surfaces;

namespace CodeSoupCafe.A2UI.Core.Tests;

public class SurfaceCommitTests
{
  private const string SurfaceId = "tasks";
  private const string Create = """{"version": "1.0", "createSurface": {"surfaceId": "tasks", "dataModel": {"tasks": [{"id": "a", "text": "Milk", "done": false}]}}}""";
  private const string Components =
    """
    {"version": "1.0", "updateComponents": {"surfaceId": "tasks", "components": [
      {"id": "root", "component": "List", "children": {"path": "/tasks", "componentId": "row"}},
      {"id": "row", "component": "Column", "children": {"path": "subitems", "componentId": "subitem"}},
      {"id": "subitem", "component": "Text", "text": {"@path": "text"}}]}}
    """;

  [Fact]
  public async Task Commit_OfAChangedValue_RaisesOnceWithThePathAndValue()
  {
    var (_, surface) = await CreateAsync();
    var commits = Record(surface);

    surface.WriteUserValue("/tasks/0/done", JsonValue.Create(true));
    surface.Commit("/tasks/0/done", "done_box").Should().BeTrue();

    var commit = commits.Should().ContainSingle().Subject;
    commit.SurfaceId.Should().Be(SurfaceId);
    commit.Path.Should().Be("/tasks/0/done");
    commit.ComponentId.Should().Be("done_box");
    commit.Value!.GetValue<bool>().Should().BeTrue();
  }

  [Fact]
  public async Task Commit_WithNoChangeFromTheAgentData_RaisesNothing()
  {
    var (_, surface) = await CreateAsync();
    var commits = Record(surface);

    surface.Commit("/tasks/0/text", "text_field").Should().BeFalse();

    commits.Should().BeEmpty();
  }

  [Fact]
  public async Task Commit_OfTheSameValueTwice_RaisesOnce()
  {
    var (_, surface) = await CreateAsync();
    var commits = Record(surface);

    surface.WriteUserValue("/tasks/0/text", JsonValue.Create("Oat milk"));
    surface.Commit("/tasks/0/text", "text_field");
    surface.Commit("/tasks/0/text", "text_field");

    commits.Should().ContainSingle();
  }

  [Fact]
  public async Task Commit_AfterTheUserTypesBackTheAgentValue_RaisesNothing()
  {
    var (_, surface) = await CreateAsync();
    var commits = Record(surface);

    surface.WriteUserValue("/tasks/0/text", JsonValue.Create("Mil"));
    surface.WriteUserValue("/tasks/0/text", JsonValue.Create("Milk"));
    surface.Commit("/tasks/0/text", "text_field");

    commits.Should().BeEmpty();
  }

  [Fact]
  public async Task AgentUpdateOnAnotherPath_KeepsTypingThatIsNotCommitted()
  {
    var (processor, surface) = await CreateAsync();
    var commits = Record(surface);

    surface.WriteUserValue("/tasks/0/text", JsonValue.Create("Oat milk"));
    await processor.ProcessJsonAsync("""{"version": "1.0", "updateDataModel": {"surfaceId": "tasks", "path": "/title", "value": "Groceries"}}""", CancellationToken.None);
    surface.Commit("/tasks/0/text", "text_field");

    commits.Should().ContainSingle().Which.Value!.GetValue<string>().Should().Be("Oat milk");
  }

  [Fact]
  public async Task AgentUpdate_OfTheCommittedPath_IsTheNewBaseline()
  {
    var (processor, surface) = await CreateAsync();
    var commits = Record(surface);

    await processor.ProcessJsonAsync("""{"version": "1.0", "updateDataModel": {"surfaceId": "tasks", "path": "/tasks/0/done", "value": true}}""", CancellationToken.None);
    surface.Commit("/tasks/0/done", "done_box");

    commits.Should().BeEmpty();
  }

  [Fact]
  public async Task AgentAppend_KeepsTypingInAnotherRow()
  {
    var (processor, surface) = await CreateAsync();
    var commits = Record(surface);

    surface.WriteUserValue("/tasks/0/text", JsonValue.Create("Oat milk"));
    await processor.ProcessJsonAsync("""{"version": "1.0", "updateDataModel": {"surfaceId": "tasks", "path": "/tasks/-", "value": {"id": "b", "text": "Eggs"}}}""", CancellationToken.None);
    surface.Commit("/tasks/0/text", "text_field");

    commits.Should().ContainSingle().Which.Value!.GetValue<string>().Should().Be("Oat milk");
  }

  [Fact]
  public async Task AgentRemovalOfAnItem_DropsPendingEditsInTheShiftedArray()
  {
    var (processor, surface) = await CreateAsync();
    await processor.ProcessJsonAsync("""{"version": "1.0", "updateDataModel": {"surfaceId": "tasks", "path": "/tasks/-", "value": {"id": "b", "text": "Eggs"}}}""", CancellationToken.None);
    var commits = Record(surface);

    surface.WriteUserValue("/tasks/1/text", JsonValue.Create("Brown eggs"));
    await processor.ProcessJsonAsync("""{"version": "1.0", "updateDataModel": {"surfaceId": "tasks", "path": "/tasks/0", "value": null}}""", CancellationToken.None);
    surface.Commit("/tasks/1/text", "text_field");

    commits.Should().BeEmpty();
  }

  [Fact]
  public async Task ParentAndChildEdits_EachCommitTheirOwnChange()
  {
    var (_, surface) = await CreateAsync();
    var commits = Record(surface);

    surface.WriteUserValue("/viewport", JsonNode.Parse("""{"scale": 2}"""));
    surface.Commit("/viewport", "canvas");
    surface.WriteUserValue("/viewport/scale", JsonValue.Create(1));
    surface.Commit("/viewport/scale", "canvas");

    commits.Select(commit => commit.Path).Should().Equal("/viewport", "/viewport/scale");
  }

  [Fact]
  public async Task AgentAppend_IsInTheBaseline_SoAnUnchangedNewRowRaisesNothing()
  {
    var (processor, surface) = await CreateAsync();
    var commits = Record(surface);

    await processor.ProcessJsonAsync("""{"version": "1.0", "updateDataModel": {"surfaceId": "tasks", "path": "/tasks/-", "value": {"id": "b", "text": "Eggs", "done": false}}}""", CancellationToken.None);
    surface.Commit("/tasks/1/text", "text_field").Should().BeFalse();

    surface.WriteUserValue("/tasks/1/text", JsonValue.Create("Brown eggs"));
    surface.Commit("/tasks/1/text", "text_field").Should().BeTrue();
    commits.Should().ContainSingle().Which.Value!.GetValue<string>().Should().Be("Brown eggs");
  }

  [Fact]
  public async Task AgentRemoval_IsInTheBaseline()
  {
    var (processor, surface) = await CreateAsync();
    var commits = Record(surface);

    await processor.ProcessJsonAsync("""{"version": "1.0", "updateDataModel": {"surfaceId": "tasks", "path": "/tasks/0/text", "value": null}}""", CancellationToken.None);
    surface.Commit("/tasks/0/text", "text_field");

    commits.Should().BeEmpty();
  }

  [Fact]
  public async Task AgentRootUpdate_ReplacesEarlierCommits()
  {
    var (processor, surface) = await CreateAsync();
    var commits = Record(surface);
    surface.WriteUserValue("/tasks/0/done", JsonValue.Create(true));
    surface.Commit("/tasks/0/done", "done_box");

    await processor.ProcessJsonAsync("""{"version": "1.0", "updateDataModel": {"surfaceId": "tasks", "value": {"tasks": [{"id": "a", "text": "Milk", "done": false}]}}}""", CancellationToken.None);
    surface.Commit("/tasks/0/done", "done_box");

    commits.Should().ContainSingle();
  }

  [Fact]
  public async Task Snapshot_KeepsTheCatalogTheFlagAndTheMetadata()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    await processor.ProcessJsonAsync("""{"version": "1.0", "createSurface": {"surfaceId": "tasks", "catalogId": "app/1.0", "sendDataModel": true, "metadata": {"owner": "manage_tasks"}}}""", CancellationToken.None);
    processor.Surfaces.TryGet(SurfaceId, out var surface);
    var restored = new A2UIProcessor(FunctionRegistry.CreateBasic());

    await restored.ProcessJsonAsync(surface.ToSnapshot().ToJson(), CancellationToken.None);

    restored.Surfaces.TryGet(SurfaceId, out var copy).Should().BeTrue();
    copy.CatalogId.Should().Be("app/1.0");
    copy.SendDataModel.Should().BeTrue();
    copy.Metadata!["owner"]!.GetValue<string>().Should().Be("manage_tasks");
  }

  [Fact]
  public async Task Snapshot_ReplayedOnANewProcessor_GivesTheSameSurface()
  {
    var (_, surface) = await CreateAsync();
    surface.WriteUserValue("/tasks/0/subitems", JsonNode.Parse("""[{"id": "b", "text": "Rye"}]"""));
    var restored = new A2UIProcessor(FunctionRegistry.CreateBasic());

    (await restored.ProcessJsonAsync(surface.ToSnapshot().ToJson(), CancellationToken.None)).Should().BeNull();

    restored.Surfaces.TryGet(SurfaceId, out var copy).Should().BeTrue();
    JsonNode.DeepEquals(copy.DataModel.Snapshot(), surface.DataModel.Snapshot()).Should().BeTrue();
    copy.ComponentIds.Should().BeEquivalentTo(surface.ComponentIds);
    foreach (var componentId in surface.ComponentIds)
    {
      copy.TryGetComponent(componentId, out var restoredComponent).Should().BeTrue();
      surface.TryGetComponent(componentId, out var original);
      JsonNode.DeepEquals(restoredComponent.Properties, original.Properties).Should().BeTrue();
    }
  }

  [Fact]
  public async Task Snapshot_OfTheSameSurface_IsTheSameText()
  {
    var (_, surface) = await CreateAsync();

    surface.ToSnapshot().ToJson().Should().Be(surface.ToSnapshot().ToJson());
  }

  [Fact]
  public async Task RestoredSurface_TreatsItsSavedDataAsTheBaseline()
  {
    var (_, surface) = await CreateAsync();
    surface.WriteUserValue("/tasks/0/text", JsonValue.Create("Oat milk"));
    var restored = new A2UIProcessor(FunctionRegistry.CreateBasic());
    await restored.ProcessJsonAsync(surface.ToSnapshot().ToJson(), CancellationToken.None);
    restored.Surfaces.TryGet(SurfaceId, out var copy);
    var commits = Record(copy);

    copy.Commit("/tasks/0/text", "text_field");

    commits.Should().BeEmpty();
  }

  [Fact]
  public async Task NestedTemplate_ResolvesTheInnerPathAgainstTheItem()
  {
    var (processor, surface) = await CreateAsync();
    surface.WriteUserValue("/tasks/0/subitems", JsonNode.Parse("""[{"text": "Rye"}, {"text": "Sourdough"}]"""));
    var row = processor.Resolver.ResolveChildren(surface.Root!["children"], new ResolutionContext(surface, BindingScope.Root)).Single();
    var subitems = processor.Resolver.ResolveChildren(row.Node!["children"], new ResolutionContext(surface, row.Scope));

    subitems.Select(subitem => processor.Resolver.ResolveString(subitem.Node!["text"], new ResolutionContext(surface, subitem.Scope)))
      .Should().Equal("Rye", "Sourdough");
  }

  private static async Task<(A2UIProcessor Processor, Surface Surface)> CreateAsync()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    (await processor.ProcessJsonAsync(Create, CancellationToken.None)).Should().BeNull();
    (await processor.ProcessJsonAsync(Components, CancellationToken.None)).Should().BeNull();
    processor.Surfaces.TryGet(SurfaceId, out var surface).Should().BeTrue();
    return (processor, surface);
  }

  private static List<ValueCommittedEventArgs> Record(Surface surface)
  {
    var commits = new List<ValueCommittedEventArgs>();
    surface.ValueCommitted += (_, commit) => commits.Add(commit);
    return commits;
  }
}
