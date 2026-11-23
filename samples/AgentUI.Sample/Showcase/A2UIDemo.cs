namespace AgentUI.Sample.Showcase;

using System.Text.Json;
using System.Text.Json.Nodes;
using AgentUI.Sample.Resources.Strings;
using CodeSoupCafe.A2UI.Core;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.A2UI.Core.Surfaces;
using CodeSoupCafe.Maui.AgentUI.Catalog;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.AgentUI.Transports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>One A2UI surface fed from a recorded JSONL stream, with the messages it sends and its live data model. The page plays the agent through PostAsync.</summary>
public sealed class A2UIDemo
{
  private const double LogFontSize = 11;
  private const string NullText = "null";

  private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

  private readonly string streamFile;
  private readonly Func<RendererToAgentEnvelope, A2UIDemo, Task>? agent;
  private readonly IActionGate? actionGate;
  private readonly CodeSoupCafeCatalogOptions catalogOptions;
  private readonly List<string> sentLines = [];
  private readonly List<string> commitLines = [];
  private IDisposable? dataModelSubscription;
  private Surface? watchedSurface;
  private InProcessA2UITransport? transport;
  private volatile bool isReadOnly;

  /// <summary>The agent callback gets every message the renderer sends, so a page can answer it.</summary>
  public A2UIDemo(string surfaceId, string streamFile, Func<RendererToAgentEnvelope, A2UIDemo, Task>? agent = null, IActionGate? actionGate = null, CodeSoupCafeCatalogOptions? catalogOptions = null)
  {
    SurfaceId = surfaceId;
    this.streamFile = streamFile;
    this.agent = agent;
    this.actionGate = actionGate;
    this.catalogOptions = catalogOptions ?? new CodeSoupCafeCatalogOptions();
    SurfaceView.SurfaceId = surfaceId;
    Messages.Text = SampleStrings.NoMessages;
    Commits.Text = SampleStrings.NoCommits;
  }

  public string SurfaceId { get; }

  public A2UISurfaceView SurfaceView { get; } = new();

  public Label Messages { get; } = new() { FontSize = LogFontSize };

  public Label DataModel { get; } = new() { FontSize = LogFontSize };

  /// <summary>One line for each ValueCommitted: what an app would save.</summary>
  public Label Commits { get; } = new() { FontSize = LogFontSize };

  public A2UISession? Session { get; private set; }

  /// <summary>The host's read-only choice. It applies to the surface now and again to each new surface, such as after Restore.</summary>
  public bool IsReadOnly
  {
    get => isReadOnly;
    set
    {
      isReadOnly = value;
      if (watchedSurface is not null)
      {
        watchedSurface.IsReadOnly = value;
      }
    }
  }

  /// <summary>The surface's data model now, or null before the surface exists.</summary>
  public JsonObject? DataModelSnapshot => Session?.Processor.Surfaces.TryGet(SurfaceId, out var surface) == true ? surface.DataModel.Snapshot() : null;

  /// <summary>A fresh session: the stream plays from the start into an empty surface.</summary>
  public async Task StartAsync()
  {
    await ResetSessionAsync();
    var streamTransport = transport;
    await using var stream = await FileSystem.OpenAppPackageFileAsync(streamFile);
    using var reader = new StreamReader(stream);
    while (await reader.ReadLineAsync() is { } line)
    {
      // A Restore or Restart while the stream plays starts a new session; the old stream stops.
      if (!ReferenceEquals(transport, streamTransport))
      {
        return;
      }

      if (!string.IsNullOrWhiteSpace(line))
      {
        await PostAsync(line);
      }
    }
  }

  /// <summary>Saves the surface as its snapshot text, drops the session, and shows the surface again from that text alone, as an app does after a restart.</summary>
  public async Task RestoreAsync()
  {
    if (Session is not { } current || !current.Processor.Surfaces.TryGet(SurfaceId, out var surface))
    {
      return;
    }

    var snapshot = surface.ToSnapshot().ToJson();
    await ResetSessionAsync();
    AddCommitLine(string.Format(System.Globalization.CultureInfo.CurrentCulture, SampleStrings.RestoredFormat, snapshot.Length));
    await PostAsync(snapshot);
  }

  /// <summary>Sends one agent envelope, as the agent would.</summary>
  public async Task PostAsync(string json)
  {
    if (transport is null)
    {
      return;
    }

    await transport.PostJsonAsync(json, CancellationToken.None);
  }

  /// <summary>Sends one agent envelope built in code.</summary>
  public Task PostAsync(JsonObject envelope) => PostAsync(envelope.ToJsonString());

  /// <summary>An updateDataModel envelope for this surface.</summary>
  public JsonObject UpdateDataModel(string path, JsonNode? value) => new()
  {
    ["version"] = A2UIConstants.ProtocolVersion,
    ["updateDataModel"] = new JsonObject { ["surfaceId"] = SurfaceId, ["path"] = path, ["value"] = value?.DeepClone() },
  };

  /// <summary>A callRendererFunction envelope, as an agent sends it.</summary>
  public static JsonObject CallRendererFunction(string functionCallId, string name, string catalogId, JsonObject arguments) => new()
  {
    ["version"] = A2UIConstants.ProtocolVersion,
    ["callRendererFunction"] = new JsonObject
    {
      ["functionCallId"] = functionCallId,
      ["callFunction"] = new JsonObject { ["@call"] = name, ["catalogId"] = catalogId, ["args"] = arguments },
    },
  };

  private async Task ResetSessionAsync()
  {
    if (Session is not null)
    {
      transport?.Complete();
      Session.Processor.Surfaces.SurfaceCreated -= OnSurfaceCreated;
      dataModelSubscription?.Dispose();
      Unwatch();
      await Session.DisposeAsync();
    }

    var services = IPlatformApplication.Current?.Services;
    var loggerFactory = services?.GetService<ILoggerFactory>() ?? NullLoggerFactory.Instance;
    var functions = FunctionRegistry.CreateBasic(new LauncherUrlOpener(loggerFactory.CreateLogger<LauncherUrlOpener>()));
    var registry = new ComponentAdapterRegistry().AddBasicCatalog().UseCodeSoupCafeCatalog(functions, catalogOptions);
    var session = new A2UISession(new A2UIProcessor(functions), registry, loggerFactory, actionGate);
    session.Processor.Surfaces.SurfaceCreated += OnSurfaceCreated;
    session.MessageSent += (_, message) => SurfaceView.Dispatcher.Dispatch(() => ShowSent(message));
    transport = new InProcessA2UITransport((message, _) => agent?.Invoke(message, this) ?? Task.CompletedTask);
    Session = session;
    sentLines.Clear();
    commitLines.Clear();
    Messages.Text = SampleStrings.NoMessages;
    Commits.Text = SampleStrings.NoCommits;
    DataModel.Text = string.Empty;
    SurfaceView.Session = session;
    _ = session.RunAsync(transport, CancellationToken.None);
  }

  // The snapshot does not carry read-only, so the host sets it before the surface gets components; the watch moves to the UI thread.
  private void OnSurfaceCreated(object? sender, Surface surface)
  {
    surface.IsReadOnly = isReadOnly;
    SurfaceView.Dispatcher.Dispatch(() => Watch(surface));
  }

  private void Watch(Surface surface)
  {
    if (Session is not { } session || !session.Processor.Surfaces.TryGet(SurfaceId, out var current) || !ReferenceEquals(current, surface))
    {
      return;
    }

    dataModelSubscription?.Dispose();
    dataModelSubscription = surface.DataModel.Subscribe(string.Empty, _ => SurfaceView.Dispatcher.Dispatch(ShowDataModel));
    Unwatch();
    watchedSurface = surface;
    surface.ValueCommitted += OnValueCommitted;

    // A switch change while the watch waited for the UI thread still applies.
    surface.IsReadOnly = isReadOnly;
    ShowDataModel();
  }

  private void Unwatch()
  {
    if (watchedSurface is not null)
    {
      watchedSurface.ValueCommitted -= OnValueCommitted;
      watchedSurface = null;
    }
  }

  private void OnValueCommitted(object? sender, ValueCommittedEventArgs commit) =>
    SurfaceView.Dispatcher.Dispatch(() => AddCommitLine(string.Format(
      System.Globalization.CultureInfo.CurrentCulture, SampleStrings.CommitLineFormat, commit.Path, commit.Value?.ToJsonString() ?? NullText, commit.ComponentId)));

  private void AddCommitLine(string line)
  {
    commitLines.Add(line);
    Commits.Text = string.Join(Environment.NewLine, commitLines);
  }

  private void ShowDataModel() => DataModel.Text = DataModelSnapshot?.ToJsonString(Indented) ?? string.Empty;

  // The data model that sendDataModel adds rides in transport metadata, so it shows on its own line.
  private void ShowSent(RendererToAgentEnvelope message)
  {
    sentLines.Add(message.ToJson());
    if (message.DataModel is { } dataModel)
    {
      sentLines.Add(string.Format(System.Globalization.CultureInfo.CurrentCulture, SampleStrings.SentDataModelFormat, dataModel.ToJsonString()));
    }

    Messages.Text = string.Join(Environment.NewLine, sentLines);
  }
}
