namespace AgentUI.Sample.AGUIPages;

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AGUI.Abstractions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Transports;

/// <summary>The agent side of the AG-UI page, scripted. It emits real AG-UI events into the transport and answers each run the transport starts. It acts only when a run starts or the page asks it to.</summary>
public sealed class ScriptedAGUIAgent
{
  public const string SurfaceId = "trip";
  public const string MapComponentId = "map";
  public const string BookActionName = "bookTrip";
  public const string LibraryCatalogId = "codesoupcafe.maui/1.0";

  private const string ThreadId = "sample-thread";
  private const string FirstActivityId = "a2ui-surface-trip";
  private const string StatusPath = "/trip/status";
  private const string DraftStatus = "Draft";
  private const string ReadyStatus = "Ready to book";
  private const string BookedStatusFormat = "Booked {0} for {1} nights. Confirmation {2}.";
  private const string BookedReplyFormat = "Your trip to {0} is booked.";
  private const string AnswerLogFormat = "The renderer answered {0}: {1}";

  private readonly string mapSvg;
  private int runNumber;
  private int callNumber;

  public ScriptedAGUIAgent(string mapSvg)
  {
    this.mapSvg = mapSvg ?? throw new ArgumentNullException(nameof(mapSvg));
    Transport = new AGUIA2UITransport(OnRunAsync);
  }

  /// <summary>The renderer reads this transport.</summary>
  public AGUIA2UITransport Transport { get; }

  /// <summary>One line for each event the agent emits and each run the renderer starts.</summary>
  public event EventHandler<string>? Logged;

  /// <summary>The first run: a building status, the painted surface, then a longer snapshot of the same activity.</summary>
  public async Task StartConversationAsync(CancellationToken cancellationToken)
  {
    var runId = NextRunId();
    await EmitAsync(new RunStartedEvent { ThreadId = ThreadId, RunId = runId }, cancellationToken);
    await EmitAsync(Snapshot(FirstActivityId, new JsonObject { [AGUIA2UIBinding.StatusKey] = "building" }), cancellationToken);
    JsonNode[] painted = [CreateSurface(), Components(), TripData()];
    await EmitAsync(Snapshot(FirstActivityId, Operations(painted)), cancellationToken);
    await EmitAsync(Snapshot(FirstActivityId, Operations([.. painted, UpdateDataModel(StatusPath, ReadyStatus)])), cancellationToken);
    await EmitAsync(new RunFinishedEvent { ThreadId = ThreadId, RunId = runId }, cancellationToken);
  }

  /// <summary>Asks the renderer to fit the map, with a CUSTOM event named a2ui. The answer arrives as a new run.</summary>
  public Task AskToZoomToFitAsync(CancellationToken cancellationToken)
  {
    var call = new JsonObject
    {
      ["version"] = A2UIConstants.ProtocolVersion,
      ["callRendererFunction"] = new JsonObject
      {
        ["functionCallId"] = string.Create(CultureInfo.InvariantCulture, $"agent_zoom_{++callNumber}"),
        ["callFunction"] = new JsonObject
        {
          ["@call"] = "zoomToFit",
          ["catalogId"] = LibraryCatalogId,
          ["args"] = new JsonObject { ["surfaceId"] = SurfaceId, ["componentId"] = MapComponentId },
        },
      },
    };
    return EmitAsync(new CustomEvent { Name = AGUIA2UIBinding.MessageName, Value = Element(call) }, cancellationToken);
  }

  // A run the renderer started: a user action, or another A2UI message such as a function answer.
  private async Task OnRunAsync(JsonObject forwardedProps, CancellationToken cancellationToken)
  {
    var runId = NextRunId();
    Log($"Run {runId} with forwardedProps {forwardedProps.ToJsonString()}");
    await EmitAsync(new RunStartedEvent { ThreadId = ThreadId, RunId = runId }, cancellationToken);
    if (forwardedProps[AGUIA2UIBinding.ActionKey]?[AGUIA2UIBinding.UserActionKey] is JsonObject action && action["name"]?.ToString() == BookActionName)
    {
      var destination = action["context"]?["destination"]?.ToString() ?? string.Empty;
      var nights = action["context"]?["nights"]?.ToString() ?? string.Empty;
      var status = string.Format(CultureInfo.InvariantCulture, BookedStatusFormat, destination, nights, runId);
      await EmitAsync(Snapshot($"a2ui-surface-{runId}", Operations([UpdateDataModel(StatusPath, status)])), cancellationToken);
      await ReplyAsync(string.Format(CultureInfo.InvariantCulture, BookedReplyFormat, destination), cancellationToken);
    }
    else if (forwardedProps[AGUIA2UIBinding.MessageName]?["rendererFunctionResponse"] is JsonObject answer)
    {
      Log(string.Format(CultureInfo.InvariantCulture, AnswerLogFormat, answer["functionCallId"], answer["value"]?.ToJsonString() ?? answer["error"]?.ToJsonString()));
    }

    await EmitAsync(new RunFinishedEvent { ThreadId = ThreadId, RunId = runId }, cancellationToken);
  }

  // Chat text rides the same run; the transport ignores it, the log shows it.
  private async Task ReplyAsync(string text, CancellationToken cancellationToken)
  {
    var messageId = $"text-{runNumber}";
    await EmitAsync(new TextMessageStartEvent { MessageId = messageId, Role = "assistant" }, cancellationToken);
    await EmitAsync(new TextMessageContentEvent { MessageId = messageId, Delta = text }, cancellationToken);
    await EmitAsync(new TextMessageEndEvent { MessageId = messageId }, cancellationToken);
  }

  private async Task EmitAsync(BaseEvent agentEvent, CancellationToken cancellationToken)
  {
    Log(Describe(agentEvent));
    await Transport.ReceiveAsync(agentEvent, cancellationToken);
  }

  private void Log(string line) => Logged?.Invoke(this, line);

  private string NextRunId() => string.Create(CultureInfo.InvariantCulture, $"run-{++runNumber}");

  private static string Describe(BaseEvent agentEvent) => agentEvent switch
  {
    ActivitySnapshotEvent snapshot => $"ACTIVITY_SNAPSHOT {snapshot.ActivityType} {snapshot.MessageId}: {snapshot.Content.GetRawText().Length} characters",
    CustomEvent custom => $"CUSTOM {custom.Name}: {custom.Value?.GetRawText()}",
    TextMessageContentEvent content => $"TEXT_MESSAGE_CONTENT: {content.Delta}",
    RunStartedEvent started => $"RUN_STARTED {started.RunId}",
    RunFinishedEvent finished => $"RUN_FINISHED {finished.RunId}",
    _ => agentEvent.GetType().Name,
  };

  private static ActivitySnapshotEvent Snapshot(string messageId, JsonObject content) => new()
  {
    MessageId = messageId,
    ActivityType = AGUIA2UIBinding.SurfaceActivityType,
    Content = Element(content),
    Replace = true,
  };

  private static JsonObject Operations(JsonNode[] operations) =>
    new() { [AGUIA2UIBinding.OperationsKey] = new JsonArray(operations.Select(operation => operation.DeepClone()).ToArray()) };

  private static JsonElement Element(JsonNode node)
  {
    using var document = JsonDocument.Parse(node.ToJsonString());
    return document.RootElement.Clone();
  }

  private static JsonObject CreateSurface() => Envelope("createSurface", new JsonObject { ["surfaceId"] = SurfaceId, ["catalogId"] = A2UIConstants.BasicCatalogId });

  private JsonObject TripData() => Envelope("updateDataModel", new JsonObject
  {
    ["surfaceId"] = SurfaceId,
    ["path"] = "/trip",
    ["value"] = new JsonObject { ["destination"] = "Lisbon", ["nights"] = 3, ["status"] = DraftStatus, ["map"] = mapSvg, ["room"] = string.Empty },
  });

  private static JsonObject UpdateDataModel(string path, string value) =>
    Envelope("updateDataModel", new JsonObject { ["surfaceId"] = SurfaceId, ["path"] = path, ["value"] = value });

  private static JsonObject Components()
  {
    static JsonObject Bind(string path) => new() { ["@path"] = path };
    JsonObject[] components =
    [
      new() { ["id"] = "root", ["component"] = "Column", ["children"] = new JsonArray("heading", "destination_field", "nights_slider", "summary", "book_button", "status_text", MapComponentId) },
      new() { ["id"] = "heading", ["component"] = "Text", ["text"] = "# Plan a trip" },
      new() { ["id"] = "destination_field", ["component"] = "TextField", ["label"] = "Destination", ["value"] = Bind("/trip/destination") },
      new() { ["id"] = "nights_slider", ["component"] = "Slider", ["label"] = "Nights", ["min"] = 1, ["max"] = 14, ["steps"] = 13, ["value"] = Bind("/trip/nights") },
      new() { ["id"] = "summary", ["component"] = "Text", ["text"] = new JsonObject { ["@call"] = "formatString", ["args"] = new JsonObject { ["value"] = "${/trip/destination} for ${/trip/nights} nights" } } },
      new()
      {
        ["id"] = "book_button", ["component"] = "Button", ["child"] = "book_label", ["variant"] = "primary",
        ["action"] = new JsonObject { ["event"] = new JsonObject { ["name"] = BookActionName, ["context"] = new JsonObject { ["destination"] = Bind("/trip/destination"), ["nights"] = Bind("/trip/nights") } } },
      },
      new() { ["id"] = "book_label", ["component"] = "Text", ["text"] = "Book" },
      new() { ["id"] = "status_text", ["component"] = "Text", ["text"] = Bind(StatusPath) },
      new()
      {
        ["id"] = MapComponentId, ["component"] = "VectorCanvas", ["@catalogId"] = LibraryCatalogId,
        ["source"] = Bind("/trip/map"), ["selectedElementId"] = Bind("/trip/room"), ["minimap"] = true,
      },
    ];
    return Envelope("updateComponents", new JsonObject { ["surfaceId"] = SurfaceId, ["components"] = new JsonArray(components) });
  }

  private static JsonObject Envelope(string message, JsonObject body) => new() { ["version"] = A2UIConstants.ProtocolVersion, [message] = body };
}
