namespace AgentUI.Sample.AGUIPages;

using AgentUI.Sample.Library;
using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;
using CodeSoupCafe.A2UI.Core;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.Maui.AgentUI.Catalog;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.AgentUI.Transports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>A2UI over AG-UI with a scripted agent: activity snapshots in, a user action as a new run, a CUSTOM a2ui function call, and the catalog context a real run carries.</summary>
public sealed class AGUIPage : ShowcasePage
{
  private const double LogFontSize = 11;
  private const double ContextHeight = 180;

  private readonly A2UISurfaceView surfaceView = new() { SurfaceId = ScriptedAGUIAgent.SurfaceId };
  private readonly Label eventLog = new() { FontSize = LogFontSize };
  private readonly Editor catalogContext = new() { IsReadOnly = true, HeightRequest = ContextHeight, FontSize = LogFontSize };
  private readonly List<string> logLines = [];
  private A2UISession? session;
  private ScriptedAGUIAgent? agent;

  public AGUIPage()
    : base(SampleStrings.AGUIPageTitle)
  {
    SetSections(
      new Label { Text = SampleStrings.AGUIPageDescription, FontSize = 13 },
      Section(SampleStrings.AgentToolsTitle, SampleStrings.AGUIToolsDescription, Wrap(
        Action(SampleStrings.StartConversationButton, () => _ = agent?.StartConversationAsync(CancellationToken.None)),
        Action(SampleStrings.AgentZoomMapButton, () => _ = agent?.AskToZoomToFitAsync(CancellationToken.None)),
        Action(SampleStrings.RestartButton, () => _ = ResetAsync()))),
      Section(SampleStrings.SurfaceTitle, SampleStrings.AGUISurfaceDescription, surfaceView),
      Section(SampleStrings.AGUIEventsTitle, SampleStrings.AGUIEventsDescription, eventLog),
      Section(SampleStrings.CatalogContextTitle, SampleStrings.CatalogContextDescription, catalogContext));
  }

  protected override async void OnAppearing()
  {
    base.OnAppearing();
    if (session is null)
    {
      await ResetAsync();
    }
  }

  // A new agent and session: the transport keeps per-activity state, so a restart needs both.
  private async Task ResetAsync()
  {
    if (session is not null)
    {
      agent?.Transport.Complete();
      await session.DisposeAsync();
    }

    var loggerFactory = Handler?.MauiContext?.Services.GetService<ILoggerFactory>() ?? NullLoggerFactory.Instance;
    var functions = FunctionRegistry.CreateBasic(new LauncherUrlOpener(loggerFactory.CreateLogger<LauncherUrlOpener>()));
    var registry = new ComponentAdapterRegistry().AddBasicCatalog().UseCodeSoupCafeCatalog(functions);
    session = new A2UISession(new A2UIProcessor(functions), registry, loggerFactory);
    agent = new ScriptedAGUIAgent(VectorCanvasPage.FloorPlanSvg);
    agent.Logged += (_, line) => Dispatcher.Dispatch(() => AddLog(line));
    logLines.Clear();
    eventLog.Text = SampleStrings.NoEvents;
    catalogContext.Text = AGUIA2UIBinding.SchemaContextDescription + Environment.NewLine + AGUIA2UIBinding.SchemaContextValue(session.CatalogSchema(CodeSoupCafeCatalog.CatalogId));
    surfaceView.Session = session;
    _ = session.RunAsync(agent.Transport, CancellationToken.None);
  }

  private void AddLog(string line)
  {
    logLines.Add(line);
    eventLog.Text = string.Join(Environment.NewLine, logLines);
  }
}
