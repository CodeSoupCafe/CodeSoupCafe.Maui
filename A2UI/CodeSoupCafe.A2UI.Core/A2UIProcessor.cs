namespace CodeSoupCafe.A2UI.Core;

using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Actions;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.A2UI.Core.Surfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>Applies agent envelopes to the surface store. Each call returns the reply for the agent, if there is one.</summary>
public sealed class A2UIProcessor : IAgentMessageHandler
{
  private readonly ConcurrentDictionary<string, TaskCompletionSource<JsonNode?>> pendingAgentCalls = new(StringComparer.Ordinal);
  private readonly ILogger<A2UIProcessor> logger;

  public A2UIProcessor(IFunctionRegistry functions, TimeProvider? timeProvider = null, ILogger<A2UIProcessor>? logger = null)
  {
    Resolver = new DynamicValueResolver(functions);
    Actions = new ActionBuilder(Resolver, timeProvider ?? TimeProvider.System);
    this.logger = logger ?? NullLogger<A2UIProcessor>.Instance;
  }

  public SurfaceStore Surfaces { get; } = new();

  public DynamicValueResolver Resolver { get; }

  public ActionBuilder Actions { get; }

  /// <summary>Parses and applies one line of the agent stream. A bad line becomes an error reply, not an exception.</summary>
  public async Task<RendererToAgentEnvelope?> ProcessJsonAsync(string json, CancellationToken cancellationToken)
  {
    AgentToRendererEnvelope envelope;
    try
    {
      envelope = AgentToRendererEnvelope.Parse(json);
    }
    catch (A2UIProtocolException exception)
    {
      logger.LogWarning("[A2UI] Rejected an envelope: {Message}", exception.Message);
      return RendererToAgentEnvelope.ForError(exception.Code, exception.Message);
    }

    return await ProcessAsync(envelope, cancellationToken);
  }

  public Task<RendererToAgentEnvelope?> ProcessAsync(AgentToRendererEnvelope envelope, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(envelope);
    return envelope.Message.AcceptAsync(this, cancellationToken);
  }

  /// <summary>The callAgentFunction message to send, and the task the matching agentFunctionResponse completes.</summary>
  public (RendererToAgentEnvelope Request, Task<JsonNode?> Result) CallAgentFunction(string surfaceId, string functionName, string catalogId, JsonObject arguments)
  {
    var functionCallId = Guid.NewGuid().ToString("N");
    var completion = new TaskCompletionSource<JsonNode?>(TaskCreationOptions.RunContinuationsAsynchronously);
    pendingAgentCalls[functionCallId] = completion;
    var request = new RendererToAgentEnvelope
    {
      CallAgentFunction = new CallAgentFunctionMessage
      {
        SurfaceId = surfaceId,
        FunctionCallId = functionCallId,
        CallFunction = new FunctionCallPayload { Call = functionName, CatalogId = catalogId, Args = arguments },
      },
    };

    return (request, completion.Task);
  }

  public Task<RendererToAgentEnvelope?> HandleAsync(CreateSurfaceMessage message, CancellationToken cancellationToken)
  {
    var surface = new Surface(message.SurfaceId, message.CatalogId, message.SendDataModel, message.Metadata);
    if (!Surfaces.TryAdd(surface))
    {
      return Reply(Error(A2UIErrorCodes.IntegrityError, $"Surface '{message.SurfaceId}' already exists. Delete it before you create it again.", message.SurfaceId));
    }

    // The specification applies dataModel before components, so the first resolution sees the initial data.
    if (message.DataModel is not null)
    {
      surface.ApplyAgentData(string.Empty, message.DataModel);
    }

    return Reply(message.Components is null ? null : ApplyComponents(surface, message.Components));
  }

  public Task<RendererToAgentEnvelope?> HandleAsync(UpdateComponentsMessage message, CancellationToken cancellationToken) =>
    Reply(Surfaces.TryGet(message.SurfaceId, out var surface) ? ApplyComponents(surface, message.Components) : MissingSurface(message.SurfaceId));

  public Task<RendererToAgentEnvelope?> HandleAsync(UpdateDataModelMessage message, CancellationToken cancellationToken)
  {
    if (!Surfaces.TryGet(message.SurfaceId, out var surface))
    {
      return Reply(MissingSurface(message.SurfaceId));
    }

    if (message.Value.ValueKind == JsonValueKind.Undefined)
    {
      return Reply(Error(A2UIErrorCodes.ValidationFailed, "updateDataModel needs a value. Send null to remove the key.", message.SurfaceId));
    }

    try
    {
      var value = message.Value.ValueKind == JsonValueKind.Null ? null : JsonNode.Parse(message.Value.GetRawText());
      surface.ApplyAgentData(message.Path ?? string.Empty, value);
      return Reply(null);
    }
    catch (A2UIProtocolException exception)
    {
      return Reply(Error(exception.Code, exception.Message, message.SurfaceId));
    }
  }

  public Task<RendererToAgentEnvelope?> HandleAsync(DeleteSurfaceMessage message, CancellationToken cancellationToken)
  {
    if (!Surfaces.TryRemove(message.SurfaceId))
    {
      logger.LogInformation("[A2UI] deleteSurface for unknown surface {SurfaceId}", message.SurfaceId);
    }

    return Reply(null);
  }

  public async Task<RendererToAgentEnvelope?> HandleAsync(CallRendererFunctionMessage message, CancellationToken cancellationToken)
  {
    var call = message.CallFunction;
    var catalogId = call.CatalogId ?? A2UIConstants.BasicCatalogId;
    if (!Resolver.Functions.TryGet(catalogId, call.Call, out var function)
        || !function.AllowedCallers.HasFlag(FunctionCallers.Agent)
        || function.RequiresUserActivation)
    {
      logger.LogWarning("[A2UI] Refused callRendererFunction {Function} in {Catalog}", call.Call, catalogId);
      return RendererToAgentEnvelope.ForFunctionError(message.FunctionCallId, A2UIErrorCodes.InvalidFunctionCall, $"The renderer does not let the agent call '{call.Call}' in catalog '{catalogId}'.");
    }

    try
    {
      var arguments = (JsonObject?)call.Args?.DeepClone() ?? [];
      var value = await function.InvokeAsync(new FunctionInvocation(arguments, FunctionCallers.Agent, null, Resolver), cancellationToken);
      return RendererToAgentEnvelope.ForFunctionValue(message.FunctionCallId, value);
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      logger.LogError(exception, "[A2UI] Renderer function {Function} failed", call.Call);
      return RendererToAgentEnvelope.ForFunctionError(message.FunctionCallId, A2UIErrorCodes.ExecutionError, exception.Message);
    }
  }

  public Task<RendererToAgentEnvelope?> HandleAsync(AgentFunctionResponseMessage message, CancellationToken cancellationToken)
  {
    if (!pendingAgentCalls.TryRemove(message.FunctionCallId, out var completion))
    {
      return Reply(RendererToAgentEnvelope.ForError(A2UIErrorCodes.InvalidFunctionCall, $"No pending callAgentFunction has id '{message.FunctionCallId}'.", functionCallId: message.FunctionCallId));
    }

    if (message.Error is { } error)
    {
      completion.SetException(new A2UIProtocolException(error.Code, error.Message));
    }
    else
    {
      completion.SetResult(message.Value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null ? null : JsonNode.Parse(message.Value.GetRawText()));
    }

    return Reply(null);
  }

  // Valid components apply; invalid ones are reported together in one error.
  private RendererToAgentEnvelope? ApplyComponents(Surface surface, IReadOnlyList<JsonObject> wireComponents)
  {
    var valid = new List<ComponentNode>(wireComponents.Count);
    var problems = new List<string>();
    foreach (var wire in wireComponents)
    {
      try
      {
        valid.Add(ComponentNode.FromWire(wire));
      }
      catch (A2UIProtocolException exception)
      {
        problems.Add(exception.Message);
      }
    }

    if (valid.Count > 0)
    {
      surface.ApplyComponents(valid);
    }

    return problems.Count == 0 ? null : Error(A2UIErrorCodes.ValidationFailed, string.Join(" ", problems), surface.SurfaceId);
  }

  private RendererToAgentEnvelope MissingSurface(string surfaceId) =>
    Error(A2UIErrorCodes.IntegrityError, $"Surface '{surfaceId}' does not exist. Send createSurface first.", surfaceId);

  private RendererToAgentEnvelope Error(string code, string message, string surfaceId)
  {
    logger.LogWarning("[A2UI] {Code} on {SurfaceId}: {Message}", code, surfaceId, message);
    return RendererToAgentEnvelope.ForError(code, message, surfaceId);
  }

  private static Task<RendererToAgentEnvelope?> Reply(RendererToAgentEnvelope? reply) => Task.FromResult(reply);
}
