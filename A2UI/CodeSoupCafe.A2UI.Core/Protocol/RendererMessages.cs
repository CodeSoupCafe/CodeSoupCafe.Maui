namespace CodeSoupCafe.A2UI.Core.Protocol;

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

/// <summary>One renderer-to-agent message. Exactly one message property is set.</summary>
public sealed class RendererToAgentEnvelope
{
  public string Version { get; init; } = A2UIConstants.ProtocolVersion;

  public ActionMessage? Action { get; init; }

  public CallAgentFunctionMessage? CallAgentFunction { get; init; }

  public RendererFunctionResponseMessage? RendererFunctionResponse { get; init; }

  public ErrorMessage? Error { get; init; }

  /// <summary>The whole data model of the source surface when it has sendDataModel on. The transport puts it in its metadata, tagged by surface id.</summary>
  [JsonIgnore]
  public JsonObject? DataModel { get; init; }

  public string ToJson() => JsonSerializer.Serialize(this, A2UIJsonContext.Default.RendererToAgentEnvelope);

  public static RendererToAgentEnvelope ForError(string code, string message, string? surfaceId = null, string? functionCallId = null) =>
    new() { Error = new ErrorMessage { Code = code, Message = message, SurfaceId = surfaceId, FunctionCallId = functionCallId } };

  public static RendererToAgentEnvelope ForFunctionValue(string functionCallId, JsonNode? value) =>
    new() { RendererFunctionResponse = new RendererFunctionResponseMessage { FunctionCallId = functionCallId, Value = value } };

  public static RendererToAgentEnvelope ForFunctionError(string functionCallId, string code, string message) =>
    new() { RendererFunctionResponse = new RendererFunctionResponseMessage { FunctionCallId = functionCallId, Error = new FunctionError(code, message) } };
}

public sealed class ActionMessage
{
  public required string Name { get; init; }

  public required string SurfaceId { get; init; }

  public required string SourceComponentId { get; init; }

  /// <summary>UTC, round-trip ("O") format, which is ISO 8601.</summary>
  public required string Timestamp { get; init; }

  public string? UserMessage { get; init; }

  public required JsonObject Context { get; init; }

  public JsonObject? Metadata { get; init; }
}

public sealed class CallAgentFunctionMessage
{
  public required string SurfaceId { get; init; }

  public required string FunctionCallId { get; init; }

  public required FunctionCallPayload CallFunction { get; init; }
}

public sealed class RendererFunctionResponseMessage
{
  public required string FunctionCallId { get; init; }

  public JsonNode? Value { get; init; }

  public FunctionError? Error { get; init; }
}

public sealed class ErrorMessage
{
  public required string Code { get; init; }

  public required string Message { get; init; }

  public string? SurfaceId { get; init; }

  public string? FunctionCallId { get; init; }
}

/// <summary>Source-generated serialization for every protocol message. No reflection.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(AgentToRendererEnvelope))]
[JsonSerializable(typeof(RendererToAgentEnvelope))]
internal sealed partial class A2UIJsonContext : JsonSerializerContext;
