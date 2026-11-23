namespace CodeSoupCafe.A2UI.Core.Protocol;

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

/// <summary>Applies each agent-to-renderer message (Visitor). The processor implements it.</summary>
public interface IAgentMessageHandler
{
  Task<RendererToAgentEnvelope?> HandleAsync(CreateSurfaceMessage message, CancellationToken cancellationToken);

  Task<RendererToAgentEnvelope?> HandleAsync(UpdateComponentsMessage message, CancellationToken cancellationToken);

  Task<RendererToAgentEnvelope?> HandleAsync(UpdateDataModelMessage message, CancellationToken cancellationToken);

  Task<RendererToAgentEnvelope?> HandleAsync(DeleteSurfaceMessage message, CancellationToken cancellationToken);

  Task<RendererToAgentEnvelope?> HandleAsync(CallRendererFunctionMessage message, CancellationToken cancellationToken);

  Task<RendererToAgentEnvelope?> HandleAsync(AgentFunctionResponseMessage message, CancellationToken cancellationToken);
}

/// <summary>One agent-to-renderer message. The reply, if any, goes back to the agent.</summary>
public interface IAgentMessage
{
  Task<RendererToAgentEnvelope?> AcceptAsync(IAgentMessageHandler handler, CancellationToken cancellationToken);

  /// <summary>The surface whose ordered queue applies this message. Null for function messages, which have no surface.</summary>
  string? TargetSurfaceId => null;
}

/// <summary>One line of the agent stream. Exactly one message property is set.</summary>
public sealed class AgentToRendererEnvelope
{
  public string? Version { get; init; }

  public CreateSurfaceMessage? CreateSurface { get; init; }

  public UpdateComponentsMessage? UpdateComponents { get; init; }

  public UpdateDataModelMessage? UpdateDataModel { get; init; }

  public DeleteSurfaceMessage? DeleteSurface { get; init; }

  public CallRendererFunctionMessage? CallRendererFunction { get; init; }

  public AgentFunctionResponseMessage? AgentFunctionResponse { get; init; }

  /// <summary>The one message in this envelope. Parse checks that there is exactly one.</summary>
  [JsonIgnore]
  public IAgentMessage Message =>
    Messages.Single();

  [JsonIgnore]
  public string? TargetSurfaceId => Message.TargetSurfaceId;

  internal IEnumerable<IAgentMessage> Messages =>
    new IAgentMessage?[] { CreateSurface, UpdateComponents, UpdateDataModel, DeleteSurface, CallRendererFunction, AgentFunctionResponse }.OfType<IAgentMessage>();

  public string ToJson() => JsonSerializer.Serialize(this, A2UIJsonContext.Default.AgentToRendererEnvelope);

  /// <summary>Parses one JSON envelope. Throws A2UIProtocolException with VALIDATION_FAILED when it does not follow v1.0.</summary>
  public static AgentToRendererEnvelope Parse(string json)
  {
    AgentToRendererEnvelope? envelope;
    try
    {
      envelope = JsonSerializer.Deserialize(json, A2UIJsonContext.Default.AgentToRendererEnvelope);
    }
    catch (JsonException exception)
    {
      throw new A2UIProtocolException(A2UIErrorCodes.ValidationFailed, $"The envelope is not valid A2UI JSON: {exception.Message}", exception);
    }

    if (envelope is null)
    {
      throw new A2UIProtocolException(A2UIErrorCodes.ValidationFailed, "The envelope is empty.");
    }

    if (envelope.Version != A2UIConstants.ProtocolVersion)
    {
      throw new A2UIProtocolException(A2UIErrorCodes.ValidationFailed, $"The envelope version must be {A2UIConstants.ProtocolVersion}.");
    }

    var count = envelope.Messages.Count();
    if (count != 1)
    {
      throw new A2UIProtocolException(A2UIErrorCodes.ValidationFailed, $"The envelope must hold exactly one message. It holds {count}.");
    }

    return envelope;
  }
}

public sealed class CreateSurfaceMessage : IAgentMessage
{
  public required string SurfaceId { get; init; }

  public string? CatalogId { get; init; }

  public bool SendDataModel { get; init; }

  public List<JsonObject>? Components { get; init; }

  public JsonObject? DataModel { get; init; }

  public JsonObject? Metadata { get; init; }

  public Task<RendererToAgentEnvelope?> AcceptAsync(IAgentMessageHandler handler, CancellationToken cancellationToken) => handler.HandleAsync(this, cancellationToken);

  string? IAgentMessage.TargetSurfaceId => SurfaceId;
}

public sealed class UpdateComponentsMessage : IAgentMessage
{
  public required string SurfaceId { get; init; }

  public required List<JsonObject> Components { get; init; }

  public Task<RendererToAgentEnvelope?> AcceptAsync(IAgentMessageHandler handler, CancellationToken cancellationToken) => handler.HandleAsync(this, cancellationToken);

  string? IAgentMessage.TargetSurfaceId => SurfaceId;
}

public sealed class UpdateDataModelMessage : IAgentMessage
{
  public required string SurfaceId { get; init; }

  public string? Path { get; init; }

  /// <summary>Undefined when the property is missing; Null when the agent removes the key.</summary>
  public JsonElement Value { get; init; }

  public Task<RendererToAgentEnvelope?> AcceptAsync(IAgentMessageHandler handler, CancellationToken cancellationToken) => handler.HandleAsync(this, cancellationToken);

  string? IAgentMessage.TargetSurfaceId => SurfaceId;
}

public sealed class DeleteSurfaceMessage : IAgentMessage
{
  public required string SurfaceId { get; init; }

  public Task<RendererToAgentEnvelope?> AcceptAsync(IAgentMessageHandler handler, CancellationToken cancellationToken) => handler.HandleAsync(this, cancellationToken);

  string? IAgentMessage.TargetSurfaceId => SurfaceId;
}

public sealed class CallRendererFunctionMessage : IAgentMessage
{
  public required string FunctionCallId { get; init; }

  public required FunctionCallPayload CallFunction { get; init; }

  public Task<RendererToAgentEnvelope?> AcceptAsync(IAgentMessageHandler handler, CancellationToken cancellationToken) => handler.HandleAsync(this, cancellationToken);
}

public sealed class AgentFunctionResponseMessage : IAgentMessage
{
  public required string FunctionCallId { get; init; }

  /// <summary>Undefined when the agent sent an error instead.</summary>
  public JsonElement Value { get; init; }

  public FunctionError? Error { get; init; }

  public Task<RendererToAgentEnvelope?> AcceptAsync(IAgentMessageHandler handler, CancellationToken cancellationToken) => handler.HandleAsync(this, cancellationToken);
}

/// <summary>A function call on the wire: the function name, its catalog, and its argument values.</summary>
public sealed class FunctionCallPayload
{
  [JsonPropertyName(A2UIConstants.CallDirective)]
  public required string Call { get; init; }

  public string? CatalogId { get; init; }

  public JsonObject? Args { get; init; }
}

public sealed record FunctionError(string Code, string Message);
