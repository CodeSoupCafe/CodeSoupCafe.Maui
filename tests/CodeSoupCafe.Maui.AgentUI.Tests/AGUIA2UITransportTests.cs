using System.Text.Json;
using System.Text.Json.Nodes;
using AGUI.Abstractions;
using CodeSoupCafe.A2UI.Core;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Catalog;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.AgentUI.Transports;

namespace CodeSoupCafe.Maui.AgentUI.Tests;

public class AGUIA2UITransportTests
{
  private const string Create = """{"version": "1.0", "createSurface": {"surfaceId": "s"}}""";
  private const string Components = """{"version": "1.0", "updateComponents": {"surfaceId": "s", "components": [{"id": "root", "component": "Text", "text": "Hi"}]}}""";
  private const string Model = """{"version": "1.0", "updateDataModel": {"surfaceId": "s", "path": "/name", "value": "Ada"}}""";

  [Fact]
  public async Task Snapshot_YieldsItsOperationsInOrder()
  {
    var harness = new Harness();

    await harness.Transport.ReceiveAsync(Snapshot("m1", Create, Components), CancellationToken.None);

    (await harness.ReadAllAsync()).Select(Kind).Should().Equal("createSurface", "updateComponents");
  }

  [Fact]
  public async Task RepeatedSnapshot_YieldsOnlyTheNewOperations()
  {
    var harness = new Harness();

    await harness.Transport.ReceiveAsync(Snapshot("m1", Create, Components), CancellationToken.None);
    await harness.Transport.ReceiveAsync(Snapshot("m1", Create, Components), CancellationToken.None);
    await harness.Transport.ReceiveAsync(Snapshot("m1", Create, Components, Model), CancellationToken.None);

    (await harness.ReadAllAsync()).Select(Kind).Should().Equal("createSurface", "updateComponents", "updateDataModel");
  }

  [Fact]
  public async Task ChangedSnapshot_ReplacesTheSurface()
  {
    var harness = new Harness();
    var otherComponents = Components.Replace("Hi", "Bye", StringComparison.Ordinal);

    await harness.Transport.ReceiveAsync(Snapshot("m1", Create, Components), CancellationToken.None);
    await harness.Transport.ReceiveAsync(Snapshot("m1", Create, otherComponents), CancellationToken.None);

    (await harness.ReadAllAsync()).Select(Kind).Should().Equal("createSurface", "updateComponents", "deleteSurface", "createSurface", "updateComponents");
  }

  [Fact]
  public async Task SnapshotThatMustNotReplace_IsIgnoredOnceSeen()
  {
    var harness = new Harness();

    await harness.Transport.ReceiveAsync(Snapshot("m1", Create), CancellationToken.None);
    await harness.Transport.ReceiveAsync(Snapshot("m1", replace: false, Create, Components), CancellationToken.None);

    (await harness.ReadAllAsync()).Select(Kind).Should().Equal("createSurface");
  }

  [Fact]
  public async Task StatusSnapshotAndOtherEvents_YieldNothing()
  {
    var harness = new Harness();

    await harness.Transport.ReceiveAsync(new ActivitySnapshotEvent { MessageId = "m1", ActivityType = AGUIA2UIBinding.SurfaceActivityType, Content = Element("""{"status": "building"}""") }, CancellationToken.None);
    await harness.Transport.ReceiveAsync(new ActivitySnapshotEvent { MessageId = "m2", ActivityType = "PLAN", Content = Element($$"""{"a2ui_operations": [{{Create}}]}""") }, CancellationToken.None);
    await harness.Transport.ReceiveAsync(new CustomEvent { Name = "other", Value = Element(Create) }, CancellationToken.None);

    (await harness.ReadAllAsync()).Should().BeEmpty();
  }

  [Fact]
  public async Task CustomEvent_CarriesAFunctionCall()
  {
    var harness = new Harness();
    var call = """{"version": "1.0", "callRendererFunction": {"functionCallId": "c1", "callFunction": {"@call": "formatString", "args": {"value": "x"}}}}""";

    await harness.Transport.ReceiveAsync(new CustomEvent { Name = AGUIA2UIBinding.MessageName, Value = Element(call) }, CancellationToken.None);

    (await harness.ReadAllAsync()).Select(Kind).Should().Equal("callRendererFunction");
  }

  [Fact]
  public async Task BadOperation_IsSkippedAndReportedToTheAgent()
  {
    var harness = new Harness();

    await harness.Transport.ReceiveAsync(Snapshot("m1", """{"version": "v0.9", "createSurface": {"surfaceId": "s"}}""", Components), CancellationToken.None);

    (await harness.ReadAllAsync()).Select(Kind).Should().Equal("updateComponents");
    harness.Runs.Should().ContainSingle();
    harness.Runs[0][AGUIA2UIBinding.MessageName]!["error"]!["code"]!.GetValue<string>().Should().Be(A2UIErrorCodes.ValidationFailed);
  }

  [Fact]
  public async Task UserAction_StartsARunWithTheA2UIActionForwardedProps()
  {
    var harness = new Harness();
    var action = new RendererToAgentEnvelope
    {
      Action = new ActionMessage { Name = "submit", SurfaceId = "s", SourceComponentId = "button", Timestamp = "2026-11-22T00:00:00.0000000Z", Context = new JsonObject { ["name"] = "Ada" } },
      DataModel = new JsonObject { ["name"] = "Ada" },
    };

    await harness.Transport.SendAsync(action, CancellationToken.None);

    var forwarded = harness.Runs.Single()[AGUIA2UIBinding.ActionKey]!;
    forwarded[AGUIA2UIBinding.UserActionKey]!["name"]!.GetValue<string>().Should().Be("submit");
    forwarded[AGUIA2UIBinding.UserActionKey]!["sourceComponentId"]!.GetValue<string>().Should().Be("button");
    forwarded[AGUIA2UIBinding.DataModelKey]!["name"]!.GetValue<string>().Should().Be("Ada");
  }

  [Fact]
  public async Task FunctionResponse_StartsARunWithTheEnvelopeUnderA2UI()
  {
    var harness = new Harness();

    await harness.Transport.SendAsync(RendererToAgentEnvelope.ForFunctionValue("c1", JsonValue.Create(true)), CancellationToken.None);

    harness.Runs.Single()[AGUIA2UIBinding.MessageName]!["rendererFunctionResponse"]!["functionCallId"]!.GetValue<string>().Should().Be("c1");
  }

  [Fact]
  public async Task Session_RendersASurfaceFromSnapshots()
  {
    var harness = new Harness();
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    await using var session = new A2UISession(processor, new ComponentAdapterRegistry().AddBasicCatalog());

    await harness.Transport.ReceiveAsync(Snapshot("m1", Create, Components, Model), CancellationToken.None);
    harness.Transport.Complete();
    await session.RunAsync(harness.Transport, CancellationToken.None);

    processor.Surfaces.TryGet("s", out var surface).Should().BeTrue();
    surface!.DataModel.Get("/name")!.GetValue<string>().Should().Be("Ada");
  }

  [Fact]
  public void SchemaContextValue_IsTheCatalogJson()
  {
    var catalog = new JsonObject { ["catalogId"] = "c", ["protocolVersion"] = "1.0", ["components"] = new JsonObject() };

    JsonNode.Parse(AGUIA2UIBinding.SchemaContextValue(catalog))!["protocolVersion"]!.GetValue<string>().Should().Be("1.0");
  }

  private static ActivitySnapshotEvent Snapshot(string messageId, params string[] operations) => Snapshot(messageId, replace: null, operations);

  private static ActivitySnapshotEvent Snapshot(string messageId, bool? replace, params string[] operations) => new()
  {
    MessageId = messageId,
    ActivityType = AGUIA2UIBinding.SurfaceActivityType,
    Content = Element($$"""{"a2ui_operations": [{{string.Join(",", operations)}}]}"""),
    Replace = replace,
  };

  private static JsonElement Element(string json) => JsonDocument.Parse(json).RootElement.Clone();

  private static string Kind(AgentToRendererEnvelope envelope) =>
    envelope.CreateSurface is not null ? "createSurface"
    : envelope.UpdateComponents is not null ? "updateComponents"
    : envelope.UpdateDataModel is not null ? "updateDataModel"
    : envelope.DeleteSurface is not null ? "deleteSurface"
    : envelope.CallRendererFunction is not null ? "callRendererFunction"
    : "agentFunctionResponse";

  private sealed class Harness
  {
    public Harness() => Transport = new AGUIA2UITransport((forwardedProps, _) =>
    {
      Runs.Add(forwardedProps);
      return Task.CompletedTask;
    });

    public AGUIA2UITransport Transport { get; }

    public List<JsonObject> Runs { get; } = [];

    public async Task<IReadOnlyList<AgentToRendererEnvelope>> ReadAllAsync()
    {
      Transport.Complete();
      var envelopes = new List<AgentToRendererEnvelope>();
      await foreach (var envelope in Transport.ReadAsync(CancellationToken.None))
      {
        envelopes.Add(envelope);
      }

      return envelopes;
    }
  }
}
