namespace AgentUI.Sample.Chat;

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AGUI.Abstractions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Transports;

/// <summary>What one finished agent run answered: a turn number, or the key of an action, a declined call, or a renderer message.</summary>
public sealed record ChatStep(int? TurnNumber, string? AnswerKey);

/// <summary>The agent side of the chat page, scripted by one scenario. It emits AG-UI events to the client and acts only when the client asks.</summary>
public sealed class ChatScenarioAgent
{
  /// <summary>Each surface has one activity id: this prefix and the surface id.</summary>
  public const string ActivityPrefix = "a2ui-surface-";

  public const string ErrorKey = "error";
  public const string FunctionResponseKey = "rendererFunctionResponse";
  public const string UnknownKey = "unknown";

  private const string ThreadId = "chat-thread";
  private const string AssistantRole = "assistant";
  private const string BuildingStatus = "building";
  private const string CallAgentFunctionKey = "callAgentFunction";
  private const string AgentFunctionResponseKey = "agentFunctionResponse";
  private const string CodeKey = "code";
  private const string MessageKey = "message";
  private const string ValueKey = "value";
  private const string FunctionCallIdKey = "functionCallId";
  private const string VersionKey = "version";
  private const string NameKey = "name";
  private const string ContextKey = "context";
  private const string CallFunctionKey = "callFunction";
  private const string ArgumentsKey = "args";
  private const int WordsPerDelta = 4;

  private readonly Func<BaseEvent, CancellationToken, ValueTask> emit;

  // One run at a time, in arrival order; a run the renderer starts during a run waits for it.
  private readonly SemaphoreSlim runGate = new(1, 1);
  private readonly Dictionary<string, List<JsonNode>> operationsBySurface = new(StringComparer.Ordinal);
  private int runNumber;
  private int nextTurn;
  private int historyGeneration;

  /// <summary>emit gets every AG-UI event in order; the client passes each one to its AGUIA2UITransport.</summary>
  public ChatScenarioAgent(ChatScenario scenario, Func<BaseEvent, CancellationToken, ValueTask> emit)
  {
    Scenario = scenario ?? throw new ArgumentNullException(nameof(scenario));
    this.emit = emit ?? throw new ArgumentNullException(nameof(emit));
  }

  public ChatScenario Scenario { get; }

  public int TurnCount => Scenario.Turns.Count;

  /// <summary>The user text of the next scripted turn, or null when every turn played.</summary>
  public string? NextUserText
  {
    get
    {
      var next = Volatile.Read(ref nextTurn);
      return next < TurnCount ? Scenario.Turns[next].User : null;
    }
  }

  /// <summary>The activity id of one surface now. A history reload starts new activities.</summary>
  public string ActivityIdOf(string surfaceId) =>
    historyGeneration == 0 ? ActivityPrefix + surfaceId : string.Create(CultureInfo.InvariantCulture, $"{ActivityPrefix}{surfaceId}-{historyGeneration}");

  /// <summary>Plays the next scripted turn as one run. Null when every turn played.</summary>
  public async Task<ChatStep?> PlayNextTurnAsync(CancellationToken cancellationToken)
  {
    await runGate.WaitAsync(cancellationToken);
    try
    {
      if (nextTurn >= TurnCount)
      {
        return null;
      }

      var turn = Scenario.Turns[nextTurn];
      Volatile.Write(ref nextTurn, nextTurn + 1);
      await PlayAsync(turn.Answer, new Dictionary<string, string>(StringComparer.Ordinal), null, cancellationToken);
      return new ChatStep(nextTurn, null);
    }
    finally
    {
      runGate.Release();
    }
  }

  /// <summary>A run the renderer started: a user action, an agent function call, or another renderer message in forwardedProps.</summary>
  public async Task<ChatStep> RunAsync(JsonObject forwardedProps, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(forwardedProps);
    await runGate.WaitAsync(cancellationToken);
    try
    {
      var route = Route(forwardedProps);
      await PlayAsync(route.Answer, route.Values, route.FunctionCallId, cancellationToken);
      return new ChatStep(null, route.Key);
    }
    finally
    {
      runGate.Release();
    }
  }

  /// <summary>The user declined a function call at the gate. The app tells the agent in a new run.</summary>
  public async Task<ChatStep> AnswerDeclinedAsync(string functionName, JsonObject? arguments, CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrEmpty(functionName);
    await runGate.WaitAsync(cancellationToken);
    try
    {
      var answer = Scenario.OnDeclined?.GetValueOrDefault(functionName);
      await PlayAsync(answer, ValuesOf(arguments), null, cancellationToken);
      return new ChatStep(null, functionName);
    }
    finally
    {
      runGate.Release();
    }
  }

  /// <summary>The app reloaded its history from snapshots into a new transport. Later operations go to new activities that edit the restored surfaces.</summary>
  public async Task RestoreHistoryAsync(CancellationToken cancellationToken)
  {
    await runGate.WaitAsync(cancellationToken);
    try
    {
      historyGeneration++;
      operationsBySurface.Clear();
    }
    finally
    {
      runGate.Release();
    }
  }

  private (string Key, ChatAnswer? Answer, Dictionary<string, string> Values, string? FunctionCallId) Route(JsonObject forwardedProps)
  {
    if (forwardedProps[AGUIA2UIBinding.ActionKey]?[AGUIA2UIBinding.UserActionKey] is JsonObject action)
    {
      var name = TextOf(action[NameKey]);
      return (name, Scenario.OnAction?.GetValueOrDefault(name), ValuesOf(action[ContextKey] as JsonObject), null);
    }

    if (forwardedProps[AGUIA2UIBinding.MessageName] is not JsonObject message)
    {
      return (UnknownKey, null, new Dictionary<string, string>(StringComparer.Ordinal), null);
    }

    if (message[CallAgentFunctionKey] is JsonObject call)
    {
      var name = TextOf(call[CallFunctionKey]?[A2UIConstants.CallDirective]);
      return (name, Scenario.OnAction?.GetValueOrDefault(name), ValuesOf(call[CallFunctionKey]?[ArgumentsKey] as JsonObject), TextOf(call[FunctionCallIdKey]));
    }

    if (message[ErrorKey] is JsonObject error)
    {
      return (ErrorKey, Scenario.OnRendererMessage, RendererValues(TextOf(error[CodeKey]), TextOf(error[MessageKey]), string.Empty, TextOf(error[FunctionCallIdKey])), null);
    }

    if (message[FunctionResponseKey] is JsonObject response)
    {
      var failure = response[ErrorKey];
      var value = response[ValueKey]?.ToJsonString() ?? string.Empty;
      return (FunctionResponseKey, Scenario.OnRendererMessage, RendererValues(TextOf(failure?[CodeKey]), TextOf(failure?[MessageKey]), value, TextOf(response[FunctionCallIdKey])), null);
    }

    return (UnknownKey, null, new Dictionary<string, string>(StringComparer.Ordinal), null);
  }

  // Text, then the surface snapshots, then CUSTOM a2ui messages. A function call always gets its response, so the renderer never waits on it.
  private async Task PlayAsync(ChatAnswer? answer, IReadOnlyDictionary<string, string> values, string? functionCallId, CancellationToken cancellationToken)
  {
    var runId = string.Create(CultureInfo.InvariantCulture, $"run-{++runNumber}");
    await emit(new RunStartedEvent { ThreadId = ThreadId, RunId = runId }, cancellationToken);
    if (answer?.Text is { Length: > 0 } text)
    {
      var messageId = string.Create(CultureInfo.InvariantCulture, $"text-{runNumber}");
      await emit(new TextMessageStartEvent { MessageId = messageId, Role = AssistantRole }, cancellationToken);
      foreach (var delta in Deltas(Fill(text, values)))
      {
        await emit(new TextMessageContentEvent { MessageId = messageId, Delta = delta }, cancellationToken);
      }

      await emit(new TextMessageEndEvent { MessageId = messageId }, cancellationToken);
    }

    if (answer?.Surface is { Length: > 0 } surfaceId)
    {
      await PlaySurfaceAsync(answer, surfaceId, cancellationToken);
    }

    foreach (var message in answer?.Messages ?? [])
    {
      await emit(new CustomEvent { Name = AGUIA2UIBinding.MessageName, Value = Element(message!) }, cancellationToken);
    }

    if (functionCallId is { Length: > 0 })
    {
      var response = new JsonObject
      {
        [VersionKey] = A2UIConstants.ProtocolVersion,
        [AgentFunctionResponseKey] = new JsonObject { [FunctionCallIdKey] = functionCallId, [ValueKey] = answer?.FunctionValue?.DeepClone() },
      };
      await emit(new CustomEvent { Name = AGUIA2UIBinding.MessageName, Value = Element(response) }, cancellationToken);
    }

    await emit(new RunFinishedEvent { ThreadId = ThreadId, RunId = runId }, cancellationToken);
  }

  // Each snapshot holds every operation of the activity so far, so a later answer adds operations to an earlier surface.
  private async Task PlaySurfaceAsync(ChatAnswer answer, string surfaceId, CancellationToken cancellationToken)
  {
    var activityId = ActivityIdOf(surfaceId);
    if (!operationsBySurface.TryGetValue(surfaceId, out var operations))
    {
      operations = [];
      operationsBySurface[surfaceId] = operations;
    }

    if (answer.Building)
    {
      await emit(Snapshot(activityId, new JsonObject { [AGUIA2UIBinding.StatusKey] = BuildingStatus }), cancellationToken);
    }

    foreach (var batch in new[] { answer.Operations, answer.MoreOperations })
    {
      if (batch is not { Count: > 0 })
      {
        continue;
      }

      operations.AddRange(batch.Select(operation => operation!.DeepClone()));
      var content = new JsonObject { [AGUIA2UIBinding.OperationsKey] = new JsonArray(operations.Select(operation => operation.DeepClone()).ToArray()) };
      await emit(Snapshot(activityId, content), cancellationToken);
    }
  }

  private static ActivitySnapshotEvent Snapshot(string activityId, JsonObject content) => new()
  {
    MessageId = activityId,
    ActivityType = AGUIA2UIBinding.SurfaceActivityType,
    Content = Element(content),
    Replace = true,
  };

  private static JsonElement Element(JsonNode node)
  {
    using var document = JsonDocument.Parse(node.ToJsonString());
    return document.RootElement.Clone();
  }

  // A few words per delta, so the client shows the text as it streams.
  private static IEnumerable<string> Deltas(string text)
  {
    var words = text.Split(' ');
    for (var index = 0; index < words.Length; index += WordsPerDelta)
    {
      var last = index + WordsPerDelta >= words.Length;
      yield return string.Join(' ', words.Skip(index).Take(WordsPerDelta)) + (last ? string.Empty : " ");
    }
  }

  private static string Fill(string text, IReadOnlyDictionary<string, string> values) =>
    values.Aggregate(text, (filled, entry) => filled.Replace("{" + entry.Key + "}", entry.Value, StringComparison.Ordinal));

  private static Dictionary<string, string> RendererValues(string code, string message, string value, string functionCallId) =>
    new(StringComparer.Ordinal) { [CodeKey] = code, [MessageKey] = message, [ValueKey] = value, [FunctionCallIdKey] = functionCallId };

  private static Dictionary<string, string> ValuesOf(JsonObject? values) =>
    (values ?? []).ToDictionary(entry => entry.Key, entry => TextOf(entry.Value), StringComparer.Ordinal);

  private static string TextOf(JsonNode? node) =>
    node is JsonValue value && value.TryGetValue<string>(out var text) ? text : node?.ToJsonString() ?? string.Empty;
}
