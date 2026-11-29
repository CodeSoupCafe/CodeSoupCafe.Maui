namespace CodeSoupCafe.A2UI.Core.Actions;

using System.Globalization;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.A2UI.Core.Surfaces;

/// <summary>A local functionCall with its arguments resolved at the gesture. RunLocal runs it.</summary>
public sealed record LocalFunctionCall(string Name, string? CatalogId, JsonObject Arguments, ResolutionContext Context);

/// <summary>A functionCall the renderer does not implement, so it goes to the agent as callAgentFunction. The catalog id is always resolved.</summary>
public sealed record AgentFunctionCall(string Name, string CatalogId, JsonObject Arguments);

/// <summary>An action resolved at the moment of the gesture: exactly one of a message for the agent, a local call, or an agent call.</summary>
public sealed record PreparedAction(string SurfaceId, string SourceComponentId, RendererToAgentEnvelope? Message, LocalFunctionCall? LocalCall, AgentFunctionCall? AgentCall = null);

/// <summary>Runs a component action from a user gesture. An event becomes an action message; a functionCall runs on the renderer.</summary>
public sealed class ActionBuilder(DynamicValueResolver resolver, TimeProvider timeProvider)
{
  private const string EventProperty = "event";
  private const string FunctionCallProperty = "functionCall";
  private const string NameProperty = "name";
  private const string UserMessageProperty = "userMessage";
  private const string ContextProperty = "context";
  private const string MetadataProperty = "metadata";
  private const string CatalogIdProperty = "catalogId";
  private const string ArgsProperty = "args";

  /// <summary>Prepares and runs the action. Returns the message for the agent, or null when the action was a local function call.</summary>
  public RendererToAgentEnvelope? Execute(Surface surface, string sourceComponentId, JsonObject action, BindingScope scope)
  {
    var prepared = Prepare(surface, sourceComponentId, action, scope);
    if (prepared.AgentCall is not null)
    {
      throw new InvalidOperationException("An agent function call needs the processor to send it; use Prepare and A2UIProcessor.CallAgentFunction.");
    }

    if (prepared.LocalCall is { } call)
    {
      RunLocal(call);
    }

    return prepared.Message;
  }

  /// <summary>Resolves the action context or the function arguments now, without side effects, so a gate can show what will happen.</summary>
  public PreparedAction Prepare(Surface surface, string sourceComponentId, JsonObject action, BindingScope scope)
  {
    ArgumentNullException.ThrowIfNull(surface);
    ArgumentNullException.ThrowIfNull(action);

    // Values resolve without user activation, so a nested openUrl cannot run before a gate approves the action.
    var context = new ResolutionContext(surface, scope);
    if (action[EventProperty] is JsonObject agentEvent)
    {
      return new PreparedAction(surface.SurfaceId, sourceComponentId, BuildEvent(surface, sourceComponentId, agentEvent, context), null);
    }

    if (action[FunctionCallProperty] is JsonObject functionCall)
    {
      var call = PrepareLocal(functionCall, context);
      var catalogId = call.CatalogId ?? surface.CatalogId;

      // A system function or one the renderer implements runs here; any other goes to the agent.
      return call.Name.StartsWith(A2UIConstants.DirectivePrefix, StringComparison.Ordinal) || resolver.Functions.TryGet(catalogId, call.Name, out _)
        ? new PreparedAction(surface.SurfaceId, sourceComponentId, null, call)
        : new PreparedAction(surface.SurfaceId, sourceComponentId, null, null, new AgentFunctionCall(call.Name, catalogId, call.Arguments));
    }

    throw new A2UIProtocolException(A2UIErrorCodes.ValidationFailed, $"The action of '{sourceComponentId}' has neither event nor functionCall.");
  }

  /// <summary>True when the action only views: a functionCall to a function its catalog registered as viewing, such as openUrl. An event is never viewing.</summary>
  public bool IsViewing(Surface surface, JsonObject action)
  {
    ArgumentNullException.ThrowIfNull(surface);
    ArgumentNullException.ThrowIfNull(action);
    return action[FunctionCallProperty] is JsonObject functionCall
      && functionCall[A2UIConstants.CallDirective] is JsonValue nameValue
      && nameValue.TryGetValue<string>(out var name)
      && resolver.Functions.IsViewing(DynamicValueResolver.ToText(functionCall[CatalogIdProperty]) ?? surface.CatalogId, name);
  }

  /// <summary>Runs a prepared local function call with user activation.</summary>
  public JsonNode? RunLocal(LocalFunctionCall call)
  {
    ArgumentNullException.ThrowIfNull(call);
    return resolver.InvokeFunction(call.Name, call.CatalogId, call.Arguments, call.Context);
  }

  private RendererToAgentEnvelope BuildEvent(Surface surface, string sourceComponentId, JsonObject agentEvent, ResolutionContext context)
  {
    var name = DynamicValueResolver.ToText(agentEvent[NameProperty]);
    if (string.IsNullOrEmpty(name))
    {
      throw new A2UIProtocolException(A2UIErrorCodes.ValidationFailed, $"The action event of '{sourceComponentId}' has no name.");
    }

    var resolvedContext = new JsonObject();
    if (agentEvent[ContextProperty] is JsonObject parameters)
    {
      foreach (var (key, value) in parameters)
      {
        resolvedContext[key] = resolver.Resolve(value, context);
      }
    }

    return new RendererToAgentEnvelope
    {
      Action = new ActionMessage
      {
        Name = name,
        SurfaceId = surface.SurfaceId,
        SourceComponentId = sourceComponentId,
        Timestamp = timeProvider.GetUtcNow().UtcDateTime.ToString("O", CultureInfo.InvariantCulture),
        UserMessage = agentEvent[UserMessageProperty] is { } userMessage ? resolver.ResolveString(userMessage, context) : null,
        Context = resolvedContext,
        Metadata = agentEvent[MetadataProperty]?.DeepClone() as JsonObject,
      },
      DataModel = surface.SendDataModel ? surface.DataModel.Snapshot() : null,
    };
  }

  private LocalFunctionCall PrepareLocal(JsonObject functionCall, ResolutionContext context)
  {
    var name = DynamicValueResolver.ToText(functionCall[A2UIConstants.CallDirective])
      ?? throw new A2UIProtocolException(A2UIErrorCodes.ValidationFailed, "A functionCall has no @call.");
    var arguments = new JsonObject();
    if (functionCall[ArgsProperty] is JsonObject argumentValues)
    {
      foreach (var (key, value) in argumentValues)
      {
        arguments[key] = resolver.Resolve(value, context);
      }
    }

    // Only the call itself runs with user activation, and only when RunLocal runs it.
    return new LocalFunctionCall(name, DynamicValueResolver.ToText(functionCall[CatalogIdProperty]), arguments, context with { IsUserActivation = true });
  }
}
