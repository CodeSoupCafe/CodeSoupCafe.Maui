namespace CodeSoupCafe.Maui.AgentUI.Transports;

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using AGUI.Abstractions;
using CodeSoupCafe.A2UI.Core.Protocol;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>The AG-UI binding names, as the AG-UI A2UI middleware uses them.</summary>
public static class AGUIA2UIBinding
{
  /// <summary>The activity type of an A2UI surface snapshot.</summary>
  public const string SurfaceActivityType = "a2ui-surface";

  /// <summary>The content key that holds the A2UI operations.</summary>
  public const string OperationsKey = "a2ui_operations";

  /// <summary>The content key of a lifecycle state before the paint: building, retrying, or failed.</summary>
  public const string StatusKey = "status";

  /// <summary>The forwardedProps key of a user action, and the key inside it.</summary>
  public const string ActionKey = "a2uiAction";

  public const string UserActionKey = "userAction";

  /// <summary>The data model that sendDataModel adds to a user action, beside userAction.</summary>
  public const string DataModelKey = "dataModel";

  /// <summary>The name of the AG-UI custom event, and the forwardedProps key, for every other A2UI message.</summary>
  public const string MessageName = "a2ui";

  /// <summary>The description of the run context entry that carries the catalog to the agent.</summary>
  public const string SchemaContextDescription =
    "A2UI Component Schema — available components for generating UI surfaces. Use these component names and properties when creating A2UI operations.";

  /// <summary>The value of the catalog context entry: the catalog JSON, which has catalogId, protocolVersion, and components.</summary>
  public static string SchemaContextValue(JsonObject catalogSchema)
  {
    ArgumentNullException.ThrowIfNull(catalogSchema);
    return catalogSchema.ToJsonString();
  }
}

/// <summary>A2UI over AG-UI. In: a2ui-surface activity snapshots, and custom events named a2ui. Out: a new run per message, with the message in forwardedProps (a2uiAction for a user action, a2ui for the rest).</summary>
public sealed class AGUIA2UITransport : IA2UITransport
{
  private readonly Func<JsonObject, CancellationToken, Task> startRun;
  private readonly ILogger logger;
  private readonly Channel<AgentToRendererEnvelope> incoming =
    Channel.CreateUnbounded<AgentToRendererEnvelope>(new UnboundedChannelOptions { SingleReader = true });
  private readonly object sync = new();
  private readonly Dictionary<string, List<JsonNode>> appliedByActivity = new(StringComparer.Ordinal);

  /// <summary>startRun gets the forwardedProps of one new AG-UI run; the app adds its thread, messages, and catalog context.</summary>
  public AGUIA2UITransport(Func<JsonObject, CancellationToken, Task> startRun, ILogger<AGUIA2UITransport>? logger = null)
  {
    this.startRun = startRun ?? throw new ArgumentNullException(nameof(startRun));
    this.logger = (ILogger?)logger ?? NullLogger.Instance;
  }

  /// <summary>Takes one AG-UI event from any run. Events that do not carry A2UI are ignored. Call it in event order.</summary>
  public async ValueTask ReceiveAsync(BaseEvent agentEvent, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(agentEvent);
    switch (agentEvent)
    {
      case ActivitySnapshotEvent { ActivityType: AGUIA2UIBinding.SurfaceActivityType } snapshot:
        await ReceiveSnapshotAsync(snapshot, cancellationToken);
        break;
      case ActivityDeltaEvent { ActivityType: AGUIA2UIBinding.SurfaceActivityType } delta:
        logger.LogError("[A2UI] An a2ui-surface activity delta for {MessageId} was dropped; only snapshots are supported", delta.MessageId);
        break;
      case CustomEvent { Name: AGUIA2UIBinding.MessageName } custom when custom.Value is { } value:
        await WriteAsync(value.GetRawText(), cancellationToken);
        break;
    }
  }

  /// <summary>Ends the agent stream, so RunAsync returns after the queued envelopes apply.</summary>
  public void Complete() => incoming.Writer.TryComplete();

  public IAsyncEnumerable<AgentToRendererEnvelope> ReadAsync(CancellationToken cancellationToken) =>
    incoming.Reader.ReadAllAsync(cancellationToken);

  public Task SendAsync(RendererToAgentEnvelope message, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(message);
    var envelope = JsonNode.Parse(message.ToJson())!.AsObject();
    JsonObject forwardedProps;
    if (message.Action is not null)
    {
      var action = new JsonObject { [AGUIA2UIBinding.UserActionKey] = envelope["action"]!.DeepClone() };
      if (message.DataModel is { } dataModel)
      {
        action[AGUIA2UIBinding.DataModelKey] = dataModel.DeepClone();
      }

      forwardedProps = new JsonObject { [AGUIA2UIBinding.ActionKey] = action };
    }
    else
    {
      forwardedProps = new JsonObject { [AGUIA2UIBinding.MessageName] = envelope };
    }

    return startRun(forwardedProps, cancellationToken);
  }

  // A snapshot holds the whole surface each time. Operations already applied for this activity are skipped; a changed earlier operation replaces the surface.
  private async Task ReceiveSnapshotAsync(ActivitySnapshotEvent snapshot, CancellationToken cancellationToken)
  {
    if (snapshot.Content.ValueKind != JsonValueKind.Object)
    {
      return;
    }

    if (!snapshot.Content.TryGetProperty(AGUIA2UIBinding.OperationsKey, out var operationsElement) || operationsElement.ValueKind != JsonValueKind.Array)
    {
      if (snapshot.Content.TryGetProperty(AGUIA2UIBinding.StatusKey, out var status))
      {
        logger.LogDebug("[A2UI] Surface activity {MessageId} is {Status}", snapshot.MessageId, status.ToString());
      }

      return;
    }

    var operations = operationsElement.EnumerateArray().Select(operation => JsonNode.Parse(operation.GetRawText())!).ToList();
    List<string> toWrite;
    lock (sync)
    {
      var seen = appliedByActivity.TryGetValue(snapshot.MessageId, out var applied);
      if (seen && snapshot.Replace == false)
      {
        return;
      }

      applied ??= [];
      var keepsEarlier = applied.Count <= operations.Count && applied.Select((operation, index) => JsonNode.DeepEquals(operation, operations[index])).All(same => same);
      toWrite = keepsEarlier
        ? operations.Skip(applied.Count).Select(operation => operation.ToJsonString()).ToList()
        : CreatedSurfaces(applied).Select(DeleteSurfaceJson).Concat(operations.Select(operation => operation.ToJsonString())).ToList();
      appliedByActivity[snapshot.MessageId] = operations;
    }

    foreach (var json in toWrite)
    {
      await WriteAsync(json, cancellationToken);
    }
  }

  // A bad operation is reported to the agent and skipped, so one bad line never stops the stream.
  private async Task WriteAsync(string json, CancellationToken cancellationToken)
  {
    AgentToRendererEnvelope envelope;
    try
    {
      envelope = AgentToRendererEnvelope.Parse(json);
    }
    catch (A2UIProtocolException exception)
    {
      logger.LogError(exception, "[A2UI] An AG-UI event carried an envelope that is not valid A2UI v1.0");
      await SendAsync(RendererToAgentEnvelope.ForError(exception.Code, exception.Message), cancellationToken);
      return;
    }

    await incoming.Writer.WriteAsync(envelope, cancellationToken);
  }

  private static IEnumerable<string> CreatedSurfaces(IEnumerable<JsonNode> operations) =>
    operations
      .Select(operation => operation["createSurface"]?["surfaceId"] is JsonValue value && value.TryGetValue<string>(out var surfaceId) ? surfaceId : null)
      .OfType<string>()
      .Distinct(StringComparer.Ordinal);

  private static string DeleteSurfaceJson(string surfaceId) =>
    new JsonObject
    {
      ["version"] = A2UIConstants.ProtocolVersion,
      ["deleteSurface"] = new JsonObject { ["surfaceId"] = surfaceId },
    }.ToJsonString();
}
