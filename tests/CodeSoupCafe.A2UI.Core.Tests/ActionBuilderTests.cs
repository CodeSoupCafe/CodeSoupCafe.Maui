using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;

namespace CodeSoupCafe.A2UI.Core.Tests;

public class ActionBuilderTests
{
  private static readonly DateTimeOffset Now = new(2026, 6, 2, 8, 57, 23, TimeSpan.FromHours(2));

  [Fact]
  public async Task Event_SpecExampleBecomesAnActionMessage()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic(), new FixedTimeProvider(Now));
    await processor.ProcessJsonAsync($$$"""{"version": "1.0", "createSurface": {"surfaceId": "contact_form_1", "components": [{{{SpecExamples.AgentEventButton}}}]}}""", CancellationToken.None);
    processor.Surfaces.TryGet("contact_form_1", out var surface);
    surface.TryGetComponent("submit_button", out var button);

    var envelope = processor.Actions.Execute(surface, button.Id, (JsonObject)button["action"]!, BindingScope.Root)!;

    var action = envelope.Action!;
    action.Name.Should().Be("submit_form");
    action.SurfaceId.Should().Be("contact_form_1");
    action.SourceComponentId.Should().Be("submit_button");
    action.UserMessage.Should().Be("Submitted order #123");
    action.Timestamp.Should().Be("2026-06-02T06:57:23.0000000Z");
    JsonNode.DeepEquals(action.Context, JsonNode.Parse("""{"itemId": "123"}""")).Should().BeTrue();
    envelope.DataModel.Should().BeNull();
  }

  [Fact]
  public async Task Event_ResolvesContextBindingsInTheItemScope()
  {
    var (processor, surface) = await BindingTests.CreateSurfaceAsync("""{"rows": [{"id": "a"}, {"id": "b"}], "total": 2}""", "[]");
    var action = (JsonObject)JsonNode.Parse("""{"event": {"name": "pick", "userMessage": {"@call": "formatString", "args": {"value": "Picked ${id}"}}, "context": {"rowId": {"@path": "id"}, "total": {"@path": "/total"}}}}""")!;

    var envelope = processor.Actions.Execute(surface, "row_button", action, BindingScope.Root.ForItem("/rows", 1))!;

    envelope.Action!.UserMessage.Should().Be("Picked b");
    JsonNode.DeepEquals(envelope.Action.Context, JsonNode.Parse("""{"rowId": "b", "total": 2}""")).Should().BeTrue();
  }

  [Fact]
  public async Task SendDataModel_AttachesASnapshot()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    await processor.ProcessJsonAsync("""{"version": "1.0", "createSurface": {"surfaceId": "s", "sendDataModel": true, "dataModel": {"name": "A"}}}""", CancellationToken.None);
    processor.Surfaces.TryGet("s", out var surface);

    var envelope = processor.Actions.Execute(surface, "b", (JsonObject)JsonNode.Parse("""{"event": {"name": "go"}}""")!, BindingScope.Root)!;
    surface.DataModel.Set("/name", "changed later");

    envelope.DataModel!["name"]!.GetValue<string>().Should().Be("A");
    envelope.ToJson().Should().NotContain("dataModel", "the transport carries the data model in its metadata");
  }

  [Fact]
  public async Task FunctionCall_RunsLocallyWithUserActivation()
  {
    var opened = new List<string>();
    var registry = FunctionRegistry.CreateBasic().Register(A2UIConstants.BasicCatalogId, new RecordingOpenUrl(opened));
    var (processor, surface) = await BindingTests.CreateSurfaceAsync("""{"url": "https://example.com"}""", "[]", registry);
    var action = (JsonObject)JsonNode.Parse("""{"functionCall": {"@call": "openUrl", "args": {"url": {"@path": "/url"}}}}""")!;

    var envelope = processor.Actions.Execute(surface, "open_link_button", action, BindingScope.Root);

    envelope.Should().BeNull();
    opened.Should().Equal("https://example.com");
  }

  [Fact]
  public async Task Prepare_RoutesAFunctionWithoutALocalImplementationToTheAgent()
  {
    var (processor, surface) = await BindingTests.CreateSurfaceAsync("""{"id": "PRV-102", "items": [1]}""", "[]");
    var remote = (JsonObject)JsonNode.Parse("""{"functionCall": {"@call": "verifyProvider", "args": {"providerId": {"@path": "/id"}}}}""")!;
    var local = (JsonObject)JsonNode.Parse("""{"functionCall": {"@call": "formatString", "args": {"value": "x"}}}""")!;

    var toAgent = processor.Actions.Prepare(surface, "verify", remote, BindingScope.Root);
    var here = processor.Actions.Prepare(surface, "format", local, BindingScope.Root);

    toAgent.AgentCall.Should().Be(toAgent.AgentCall! with { Name = "verifyProvider", CatalogId = surface.CatalogId });
    toAgent.AgentCall!.Arguments["providerId"]!.GetValue<string>().Should().Be("PRV-102");
    toAgent.LocalCall.Should().BeNull();
    here.LocalCall!.Name.Should().Be("formatString");
    here.AgentCall.Should().BeNull();
  }

  [Fact]
  public async Task Prepare_HasNoSideEffectsSoAGateDecidesFirst()
  {
    var opener = new RecordingOpener();
    var registry = FunctionRegistry.CreateBasic(opener);
    var (processor, surface) = await BindingTests.CreateSurfaceAsync("{}", "[]", registry);
    var nested = (JsonObject)JsonNode.Parse("""{"event": {"name": "go", "context": {"x": {"@call": "openUrl", "args": {"url": "https://example.com/nested"}}}}}""")!;
    var call = (JsonObject)JsonNode.Parse("""{"functionCall": {"@call": "openUrl", "args": {"url": "https://example.com/open"}}}""")!;

    var prepareNested = () => processor.Actions.Prepare(surface, "b", nested, BindingScope.Root);
    var prepared = processor.Actions.Prepare(surface, "b", call, BindingScope.Root);
    var openedBeforeRun = opener.Opened.Count;
    processor.Actions.RunLocal(prepared.LocalCall!);

    prepareNested.Should().Throw<A2UIProtocolException>().Which.Code.Should().Be(A2UIErrorCodes.ExpressionError);
    openedBeforeRun.Should().Be(0);
    opener.Opened.Should().Equal(new Uri("https://example.com/open"));
  }

  private sealed class RecordingOpener : IUrlOpener
  {
    public List<Uri> Opened { get; } = [];

    public void Open(Uri url) => Opened.Add(url);
  }

  private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
  {
    public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
  }

  private sealed class RecordingOpenUrl(List<string> opened) : IRendererFunction
  {
    public string Name => "openUrl";

    public FunctionCallers AllowedCallers => FunctionCallers.Renderer;

    public bool RequiresUserActivation => true;

    public JsonObject Definition => new();

    public JsonNode? Invoke(FunctionInvocation invocation)
    {
      opened.Add(DynamicValueResolver.ToText(invocation.Arguments["url"])!);
      return null;
    }
  }
}
