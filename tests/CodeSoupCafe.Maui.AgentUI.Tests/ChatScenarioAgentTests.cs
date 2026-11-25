using System.Text.Json.Nodes;
using System.Threading.Channels;
using AgentUI.Sample.Chat;
using AGUI.Abstractions;
using CodeSoupCafe.A2UI.Core;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.A2UI.Core.Surfaces;
using CodeSoupCafe.Maui.AgentUI.Catalog;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.AgentUI.Transports;

namespace CodeSoupCafe.Maui.AgentUI.Tests;

public class ChatScenarioAgentTests
{
  // A guard so a broken script fails the test instead of hanging it.
  private static readonly TimeSpan Guard = TimeSpan.FromSeconds(10);

  public static TheoryData<string> BundledIds() => ChatScenarioTests.BundledIds();

  [Fact]
  public async Task Turn_EmitsRunTextBuildingAndPaintedSnapshotInOrder()
  {
    await using var host = new Host("tasks");
    var painted = host.WaitForValueAsync("packing", "/items", value => value is JsonArray { Count: 3 });

    var step = await host.Agent.PlayNextTurnAsync(CancellationToken.None);
    await painted.WaitAsync(Guard);

    step.Should().Be(new ChatStep(1, null));
    var kinds = host.Events.Select(Describe).Distinct().ToArray();
    kinds.Should().Equal("RUN_STARTED", "TEXT_MESSAGE_START", "TEXT_MESSAGE_CONTENT", "TEXT_MESSAGE_END", "SNAPSHOT a2ui-surface-packing status", "SNAPSHOT a2ui-surface-packing operations", "RUN_FINISHED");
    host.TextSince(0).Should().Be("Here is a list. Tick what you packed, and add a note if you like.");
    host.Agent.NextUserText.Should().BeNull();
  }

  [Fact]
  public async Task ActionAnswer_AddsOperationsToTheEarlierActivity()
  {
    await using var host = new Host("tasks");
    var painted = host.WaitForValueAsync("packing", "/items", value => value is JsonArray { Count: 3 });
    await host.Agent.PlayNextTurnAsync(CancellationToken.None);
    await painted.WaitAsync(Guard);
    var mark = host.Events.Count;
    var added = host.WaitForValueAsync("packing", "/items/3/name", value => value?.ToString() == "Sunscreen");

    await host.SendEventAsync("packing", "p_add");
    var step = await host.NextRendererRunAsync();
    await added.WaitAsync(Guard);

    step.Should().Be(new ChatStep(null, "addItem"));
    host.Events.Skip(mark).OfType<ActivitySnapshotEvent>().Should().ContainSingle().Which.MessageId.Should().Be("a2ui-surface-packing");
    host.TextSince(mark).Should().Be("Added sunscreen to your list.");
    host.Errors.Should().BeEmpty();
  }

  [Fact]
  public async Task LastTurn_EditsTheFirstTurnsSurface()
  {
    await using var host = new Host("history");
    var moved = host.WaitForValueAsync("saturday", "/plan/0/time", value => value?.ToString() == "10:00");

    while (await host.Agent.PlayNextTurnAsync(CancellationToken.None) is not null)
    {
    }

    await moved.WaitAsync(Guard);
    host.Events.OfType<ActivitySnapshotEvent>().Last().MessageId.Should().Be("a2ui-surface-saturday");
    host.Processor.Surfaces.TryGet("film", out _).Should().BeTrue();
  }

  [Fact]
  public async Task BadEnvelope_TheRendererReportsIt_AndTheAgentAnswersWithItsCode()
  {
    await using var host = new Host("renderer-error");

    await host.Agent.PlayNextTurnAsync(CancellationToken.None);
    var mark = host.Events.Count;
    var step = await host.NextRendererRunAsync();

    step.Should().Be(new ChatStep(null, ChatScenarioAgent.ErrorKey));
    var text = host.TextSince(mark);
    text.Should().StartWith("The renderer reported ").And.NotContain("{code}").And.NotContain("{message}");
    text.Should().NotStartWith("The renderer reported :");
  }

  [Fact]
  public async Task AllowedFunctionCall_GetsItsResponse_AndADeclinedOneGetsAnAnswer()
  {
    await using var host = new Host("gated-function");
    var painted = host.WaitForValueAsync("flight", "/flight", value => value?.ToString() == "TP1946");
    await host.Agent.PlayNextTurnAsync(CancellationToken.None);
    await painted.WaitAsync(Guard);
    var checkedStatus = host.WaitForValueAsync("flight", "/status", value => value?.ToString()?.StartsWith("On time", StringComparison.Ordinal) == true);
    var mark = host.Events.Count;

    await host.RunActionAsync("flight", "g_check");
    var step = await host.NextRendererRunAsync();
    await checkedStatus.WaitAsync(Guard);

    step.Should().Be(new ChatStep(null, "checkFlight"));
    host.TextSince(mark).Should().Be("Flight TP1946 is on time. It leaves at 14:05 from gate 12.");
    host.Events.Skip(mark).OfType<CustomEvent>().Should().ContainSingle().Which.Value!.Value.GetRawText().Should().Contain("agentFunctionResponse");
    host.Errors.Should().BeEmpty();

    mark = host.Events.Count;
    var declined = await host.Agent.AnswerDeclinedAsync("checkFlight", new JsonObject { ["flight"] = "TP1946" }, CancellationToken.None);

    declined.Should().Be(new ChatStep(null, "checkFlight"));
    host.TextSince(mark).Should().StartWith("OK. I did not check flight TP1946.");
  }

  [Fact]
  public async Task AfterHistoryReload_ALaterAnswerUsesANewActivityWithOnlyItsOwnOperations()
  {
    await using var host = new Host("restore");
    var painted = host.WaitForValueAsync("shopping", "/items", value => value is JsonArray { Count: 3 });
    while (await host.Agent.PlayNextTurnAsync(CancellationToken.None) is not null)
    {
    }

    await painted.WaitAsync(Guard);
    await host.Agent.RestoreHistoryAsync(CancellationToken.None);
    var mark = host.Events.Count;

    await host.SendEventAsync("shopping", "o_order");
    await host.NextRendererRunAsync();

    var snapshot = host.Events.Skip(mark).OfType<ActivitySnapshotEvent>().Should().ContainSingle().Subject;
    snapshot.MessageId.Should().Be("a2ui-surface-shopping-1");
    snapshot.Content.GetProperty(AGUIA2UIBinding.OperationsKey).GetArrayLength().Should().Be(1);
  }

  [Theory]
  [MemberData(nameof(BundledIds))]
  public async Task EveryScenario_PlaysEveryTurnWithNoProcessorError(string id)
  {
    await using var host = new Host(id);

    while (await host.Agent.PlayNextTurnAsync(CancellationToken.None) is not null)
    {
    }

    await host.DrainAsync();
    host.Errors.Should().BeEmpty();
    host.Events.OfType<RunFinishedEvent>().Should().HaveCountGreaterThanOrEqualTo(host.Agent.TurnCount);
  }

  private static string Describe(BaseEvent agentEvent) => agentEvent switch
  {
    ActivitySnapshotEvent snapshot => $"SNAPSHOT {snapshot.MessageId} {(snapshot.Content.TryGetProperty(AGUIA2UIBinding.OperationsKey, out _) ? "operations" : "status")}",
    RunStartedEvent => "RUN_STARTED",
    RunFinishedEvent => "RUN_FINISHED",
    TextMessageStartEvent => "TEXT_MESSAGE_START",
    TextMessageContentEvent => "TEXT_MESSAGE_CONTENT",
    TextMessageEndEvent => "TEXT_MESSAGE_END",
    _ => agentEvent.GetType().Name,
  };

  /// <summary>The page's role without MAUI: every agent event goes to the transport, and every run the transport starts goes to the agent.</summary>
  private sealed class Host : IAsyncDisposable
  {
    private readonly object sync = new();
    private readonly List<BaseEvent> events = [];
    private readonly List<RendererToAgentEnvelope> sent = [];
    private readonly Channel<Task<ChatStep>> rendererRuns = Channel.CreateUnbounded<Task<ChatStep>>();
    private readonly Task running;

    public Host(string scenarioId)
    {
      var functions = FunctionRegistry.CreateBasic();
      var registry = new ComponentAdapterRegistry().AddBasicCatalog().UseCodeSoupCafeCatalog(functions);
      Processor = new A2UIProcessor(functions);
      Session = new A2UISession(Processor, registry);
      Session.MessageSent += (_, message) =>
      {
        lock (sync)
        {
          sent.Add(message);
        }
      };
      Transport = new AGUIA2UITransport(StartRun);
      Agent = new ChatScenarioAgent(ChatScenarioTests.Load(scenarioId), EmitAsync);
      running = Session.RunAsync(Transport, CancellationToken.None);
    }

    public A2UIProcessor Processor { get; }

    public A2UISession Session { get; }

    public AGUIA2UITransport Transport { get; }

    public ChatScenarioAgent Agent { get; }

    public IReadOnlyList<BaseEvent> Events
    {
      get
      {
        lock (sync)
        {
          return [.. events];
        }
      }
    }

    public IReadOnlyList<RendererToAgentEnvelope> Errors
    {
      get
      {
        lock (sync)
        {
          return [.. sent.Where(message => message.Error is not null)];
        }
      }
    }

    /// <summary>The chat text the agent streamed after the mark.</summary>
    public string TextSince(int mark) => string.Concat(Events.Skip(mark).OfType<TextMessageContentEvent>().Select(content => content.Delta));

    /// <summary>The step of the next run the renderer started.</summary>
    public async Task<ChatStep> NextRendererRunAsync()
    {
      var run = await rendererRuns.Reader.ReadAsync().AsTask().WaitAsync(Guard);
      return await run.WaitAsync(Guard);
    }

    /// <summary>Sends the event action of one component, as a tap does.</summary>
    public Task SendEventAsync(string surfaceId, string componentId)
    {
      var (surface, component) = Find(surfaceId, componentId);
      var action = Processor.Actions.Prepare(surface, componentId, (JsonObject)component["action"]!.DeepClone(), BindingScope.Root);
      return Session.SendAsync(action.Message!, CancellationToken.None);
    }

    /// <summary>Runs the action of one component through the session's action chain, as a tap does.</summary>
    public async Task RunActionAsync(string surfaceId, string componentId)
    {
      var (surface, component) = Find(surfaceId, componentId);
      var action = Processor.Actions.Prepare(surface, componentId, (JsonObject)component["action"]!.DeepClone(), BindingScope.Root);
      await Session.ActionHandler.HandleAsync(new ActionRequest(surface, component, action), CancellationToken.None);
    }

    /// <summary>Completes when the value at the path matches, from the data model's own change events.</summary>
    public Task WaitForValueAsync(string surfaceId, string path, Func<JsonNode?, bool> matches)
    {
      var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
      void Watch(Surface surface)
      {
        void Check(string _)
        {
          if (matches(surface.DataModel.Get(path)))
          {
            done.TrySetResult();
          }
        }

        surface.DataModel.Subscribe(string.Empty, Check);
        Check(string.Empty);
      }

      Processor.Surfaces.SurfaceCreated += (_, surface) =>
      {
        if (surface.SurfaceId == surfaceId)
        {
          Watch(surface);
        }
      };
      if (Processor.Surfaces.TryGet(surfaceId, out var existing))
      {
        Watch(existing);
      }

      return done.Task;
    }

    /// <summary>Ends the agent stream and waits until every queued envelope applied.</summary>
    public async Task DrainAsync()
    {
      Transport.Complete();
      await running.WaitAsync(Guard);
    }

    public async ValueTask DisposeAsync()
    {
      Transport.Complete();
      await running;
      await Session.DisposeAsync();
    }

    private (Surface Surface, ComponentNode Component) Find(string surfaceId, string componentId)
    {
      Processor.Surfaces.TryGet(surfaceId, out var surface).Should().BeTrue();
      surface.TryGetComponent(componentId, out var component).Should().BeTrue();
      return (surface, component);
    }

    private async ValueTask EmitAsync(BaseEvent agentEvent, CancellationToken cancellationToken)
    {
      lock (sync)
      {
        events.Add(agentEvent);
      }

      await Transport.ReceiveAsync(agentEvent, cancellationToken);
    }

    // The run starts on its own, so a run the transport starts inside another run never waits on it inline.
    private Task StartRun(JsonObject forwardedProps, CancellationToken cancellationToken)
    {
      rendererRuns.Writer.TryWrite(Agent.RunAsync(forwardedProps, cancellationToken));
      return Task.CompletedTask;
    }
  }
}
