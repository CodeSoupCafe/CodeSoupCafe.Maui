using System.Text.Json.Nodes;
using AgentUI.Sample.AGUIPages;
using CodeSoupCafe.A2UI.Core;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.A2UI.Core.Surfaces;
using CodeSoupCafe.Maui.AgentUI.Catalog;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.Graphics.Vector;
using Microsoft.Extensions.Logging.Abstractions;

namespace CodeSoupCafe.Maui.AgentUI.Tests;

public class ScriptedAGUIAgentTests
{
  private const string Map = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 100 100\"><rect id=\"kitchen\" width=\"50\" height=\"50\"/></svg>";

  // A guard so a broken script fails the test instead of hanging it.
  private static readonly TimeSpan Guard = TimeSpan.FromSeconds(10);

  [Fact]
  public async Task FirstRun_PaintsTheTripSurfaceAndAppliesTheLongerSnapshot()
  {
    await using var host = new Host();
    var ready = host.WaitForStatusAsync(status => status == "Ready to book");

    await host.Agent.StartConversationAsync(CancellationToken.None);
    await ready.WaitAsync(Guard);

    host.Surface.DataModel.Get("/trip/destination")!.GetValue<string>().Should().Be("Lisbon");
    host.LogLines.Should().Contain(line => line.StartsWith("ACTIVITY_SNAPSHOT a2ui-surface a2ui-surface-trip", StringComparison.Ordinal));
    host.Errors.Should().BeEmpty();
  }

  [Fact]
  public async Task BookAction_StartsARun_TheAgentAnswersWithANewSnapshot()
  {
    await using var host = new Host();
    var ready = host.WaitForStatusAsync(status => status == "Ready to book");
    await host.Agent.StartConversationAsync(CancellationToken.None);
    await ready.WaitAsync(Guard);
    var booked = host.WaitForStatusAsync(status => status?.StartsWith("Booked", StringComparison.Ordinal) == true);

    host.Surface.TryGetComponent("book_button", out var button).Should().BeTrue();
    var action = host.Processor.Actions.Prepare(host.Surface, "book_button", (JsonObject)button["action"]!.DeepClone(), BindingScope.Root);
    await host.Session.SendAsync(action.Message!, CancellationToken.None);
    await booked.WaitAsync(Guard);

    host.Surface.DataModel.Get("/trip/status")!.GetValue<string>().Should().StartWith("Booked Lisbon for 3 nights");
    host.LogLines.Should().Contain(line => line.Contains("\"a2uiAction\"", StringComparison.Ordinal));
  }

  [Fact]
  public async Task ZoomCall_ReachesTheCanvasAndTheAnswerComesBackAsARun()
  {
    await using var host = new Host();
    var ready = host.WaitForStatusAsync(status => status == "Ready to book");
    await host.Agent.StartConversationAsync(CancellationToken.None);
    await ready.WaitAsync(Guard);
    using var renderer = new SurfaceRenderer(host.Session, host.Surface, null, NullLogger.Instance);
    var canvas = (VectorCanvasAdapter.CanvasView)renderer.RenderedViews[ScriptedAGUIAgent.MapComponentId];
    canvas.Document = await SvgVectorSource.FromMarkup(Map).LoadAsync(CancellationToken.None);
    canvas.Viewport.Apply(new VectorViewportState(4, 10, 10, 0));
    var answered = host.WaitForLogAsync(line => line.StartsWith("The renderer answered agent_zoom_1", StringComparison.Ordinal));

    await host.Agent.AskToZoomToFitAsync(CancellationToken.None);
    var answer = await answered.WaitAsync(Guard);

    answer.Should().EndWith("true");
    canvas.Viewport.State.Should().Be(new VectorViewportState(1, 50, 50, 0));
  }

  private sealed class Host : IAsyncDisposable
  {
    private readonly object sync = new();
    private readonly List<string> log = [];
    private readonly List<RendererToAgentEnvelope> sent = [];
    private readonly List<(Func<string, bool> Matches, TaskCompletionSource<string> Done)> logWaiters = [];
    private readonly Task running;

    // A canvas load ends on another thread, so it is held until the test body is done.
    private readonly GatedVectorSourceResolver sourceResolver = new();

    public Host()
    {
      var functions = FunctionRegistry.CreateBasic();
      var registry = new ComponentAdapterRegistry().AddBasicCatalog().UseCodeSoupCafeCatalog(functions, new CodeSoupCafeCatalogOptions { SourceResolver = sourceResolver });
      Processor = new A2UIProcessor(functions);
      Session = new A2UISession(Processor, registry);
      Session.MessageSent += (_, message) =>
      {
        lock (sync)
        {
          sent.Add(message);
        }
      };
      Agent = new ScriptedAGUIAgent(Map);
      Agent.Logged += (_, line) => OnLogged(line);
      running = Session.RunAsync(Agent.Transport, CancellationToken.None);
    }

    public A2UIProcessor Processor { get; }

    public A2UISession Session { get; }

    public ScriptedAGUIAgent Agent { get; }

    public IReadOnlyList<string> LogLines
    {
      get
      {
        lock (sync)
        {
          return [.. log];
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

    public Surface Surface =>
      Processor.Surfaces.TryGet(ScriptedAGUIAgent.SurfaceId, out var surface) ? surface : throw new InvalidOperationException("No trip surface yet.");

    /// <summary>Completes when /trip/status matches, from the data model's own change events.</summary>
    public Task WaitForStatusAsync(Func<string?, bool> matches)
    {
      var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
      void Watch(Surface surface)
      {
        void Check(string _)
        {
          if (matches(surface.DataModel.Get("/trip/status")?.ToString()))
          {
            done.TrySetResult();
          }
        }

        surface.DataModel.Subscribe("/trip/status", Check);
        Check(string.Empty);
      }

      Processor.Surfaces.SurfaceCreated += (_, surface) =>
      {
        if (surface.SurfaceId == ScriptedAGUIAgent.SurfaceId)
        {
          Watch(surface);
        }
      };
      if (Processor.Surfaces.TryGet(ScriptedAGUIAgent.SurfaceId, out var existing))
      {
        Watch(existing);
      }

      return done.Task;
    }

    /// <summary>Completes with the first agent log line that matches.</summary>
    public Task<string> WaitForLogAsync(Func<string, bool> matches)
    {
      var done = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
      lock (sync)
      {
        logWaiters.Add((matches, done));
      }

      return done.Task;
    }

    public async ValueTask DisposeAsync()
    {
      sourceResolver.Open();
      Agent.Transport.Complete();
      await running;
      await Session.DisposeAsync();
    }

    private void OnLogged(string line)
    {
      (Func<string, bool> Matches, TaskCompletionSource<string> Done)[] waiters;
      lock (sync)
      {
        log.Add(line);
        waiters = [.. logWaiters];
      }

      foreach (var waiter in waiters.Where(waiter => waiter.Matches(line)))
      {
        waiter.Done.TrySetResult(line);
      }
    }
  }
}
