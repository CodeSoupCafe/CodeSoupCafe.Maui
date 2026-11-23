using CodeSoupCafe.A2UI.Core;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Catalog;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Tests;
using Microsoft.Extensions.Logging.Abstractions;

namespace CodeSoupCafe.Maui.AgentUI.Tests;

public class CalendarAdapterTests
{
  private const string Create = """{"version": "1.0", "createSurface": {"surfaceId": "s"}}""";
  private const string Calendar =
    """
    {"version": "1.0", "updateComponents": {"surfaceId": "s", "components": [{"id": "root", "component": "Calendar", "@catalogId": "codesoupcafe.maui/1.0",
      "events": {"@path": "/events"}, "view": {"@path": "/view"}, "selectedDate": {"@path": "/selected"},
      "action": {"event": {"name": "calendarTapped", "context": {"source": "agent"}}}}]}}
    """;

  public CalendarAdapterTests() => InlineDispatcher.Install();

  [Fact]
  public async Task Events_ParseFromTheDataModel_AndTheViewPicksTheMode()
  {
    await using var host = new Host();
    await host.ApplyAsync(Create);
    await host.ApplyAsync(Model("""
      {"view": "week", "selected": "2026-11-22", "events": [
        {"id": "a", "title": "Review", "start": "2026-11-22T10:00:00+00:00", "end": "2026-11-22T11:00:00+00:00", "color": "#7E57C2"},
        {"id": "b", "title": "Release", "start": "2026-11-24T09:00:00Z"}]}
      """));
    await host.ApplyAsync(Calendar);
    using var renderer = host.Render();

    var calendar = renderer.RootView.Should().BeOfType<CalendarAdapter.CalendarComponentView>().Subject;

    calendar.Events!.Select(calendarEvent => calendarEvent.Id).Should().Equal("a", "b");
    calendar.Events![0].Color.Should().NotBeNull();
    calendar.Events![1].IsAllDay.Should().BeTrue();
    calendar.Mode.Should().Be(CalendarViewMode.Week);
    calendar.SelectedDate.Should().Be(new DateTime(2026, 11, 22));
    host.Errors.Should().BeEmpty();
  }

  [Fact]
  public async Task BadEvent_IsSkippedAndReportedOnce()
  {
    await using var host = new Host();
    await host.ApplyAsync(Create);
    await host.ApplyAsync(Model("""{"view": "month", "events": [{"id": "x"}, {"id": "y", "title": "Ok", "start": "2026-11-22T10:00:00Z"}, {"id": "z", "title": "Bad time", "start": "noon"}]}"""));
    await host.ApplyAsync(Calendar);
    using var renderer = host.Render();

    ((CalendarView)renderer.RootView!).Events!.Select(calendarEvent => calendarEvent.Id).Should().Equal("y");
    host.Errors.Select(error => error.Error!.Code).Should().Equal(A2UIErrorCodes.ValidationFailed, A2UIErrorCodes.ValidationFailed);
  }

  [Fact]
  public async Task SelectedDate_IsTwoWay()
  {
    await using var host = new Host();
    await host.ApplyAsync(Create);
    await host.ApplyAsync(Model("""{"selected": "2026-11-22", "events": []}"""));
    await host.ApplyAsync(Calendar);
    using var renderer = host.Render();
    var calendar = (CalendarView)renderer.RootView!;

    calendar.SelectedDate = new DateTime(2026, 11, 23);

    host.Surface.DataModel.Get("/selected")!.GetValue<string>().Should().Be("2026-11-23");
  }

  [Fact]
  public async Task DayTap_RunsTheActionWithTheDate_TheAgentKeysStay()
  {
    await using var host = new Host();
    await host.ApplyAsync(Create);
    await host.ApplyAsync(Model("""{"events": []}"""));
    await host.ApplyAsync(Calendar);
    using var renderer = host.Render();
    var calendar = (CalendarView)renderer.RootView!;
    var sent = host.WaitForActionAsync();

    calendar.Calendar.DayTappedCommand.Execute(new DateTime(2026, 11, 25));
    var action = await sent.WaitAsync(TimeSpan.FromSeconds(10));

    action.Context["date"]!.GetValue<string>().Should().Be("2026-11-25");
    action.Context["source"]!.GetValue<string>().Should().Be("agent");
  }

  [Fact]
  public async Task ReadOnly_TapSelectsNothing_AndRunsNoAction()
  {
    await using var host = new Host();
    await host.ApplyAsync(Create);
    await host.ApplyAsync(Model("""{"selected": "2026-11-22", "events": [{"id": "a", "title": "Review", "start": "2026-11-22T10:00:00+00:00"}]}"""));
    await host.ApplyAsync(Calendar);
    using var renderer = host.Render();
    var calendar = (CalendarView)renderer.RootView!;
    var commits = new List<CodeSoupCafe.A2UI.Core.Surfaces.ValueCommittedEventArgs>();
    host.Surface.ValueCommitted += (_, commit) => commits.Add(commit);

    host.Surface.IsReadOnly = true;
    calendar.SelectedDate = new DateTime(2026, 11, 23);
    calendar.Calendar.DayTappedCommand.Execute(new DateTime(2026, 11, 23));

    calendar.SelectedDate.Should().Be(new DateTime(2026, 11, 22));
    host.Surface.DataModel.Get("/selected")!.GetValue<string>().Should().Be("2026-11-22");
    commits.Should().BeEmpty();
    host.Actions.Should().BeEmpty();
  }

  private static string Model(string valueJson) => $$$"""{"version": "1.0", "updateDataModel": {"surfaceId": "s", "path": "/", "value": {{{valueJson}}}}}""";

  private sealed class Host : IAsyncDisposable
  {
    private readonly object sync = new();
    private readonly List<RendererToAgentEnvelope> sent = [];
    private TaskCompletionSource<ActionMessage>? actionWaiter;

    public Host()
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

        if (message.Action is { } action)
        {
          actionWaiter?.TrySetResult(action);
        }
      };
    }

    public A2UIProcessor Processor { get; }

    public A2UISession Session { get; }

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

    public IReadOnlyList<RendererToAgentEnvelope> Actions
    {
      get
      {
        lock (sync)
        {
          return [.. sent.Where(message => message.Action is not null)];
        }
      }
    }

    public CodeSoupCafe.A2UI.Core.Surfaces.Surface Surface => Processor.Surfaces.TryGet("s", out var surface) ? surface : throw new InvalidOperationException("No surface yet.");

    public Task ApplyAsync(string json) => Session.ApplyAsync(AgentToRendererEnvelope.Parse(json));

    // An action goes to the agent on a task, so the test waits for the send.
    public Task<ActionMessage> WaitForActionAsync()
    {
      actionWaiter = new TaskCompletionSource<ActionMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
      return actionWaiter.Task;
    }

    // No dispatcher for the renderer: each change flushes at once on the thread that made it.
    public SurfaceRenderer Render() => new(Session, Surface, null, NullLogger.Instance);

    public ValueTask DisposeAsync() => Session.DisposeAsync();
  }
}
