namespace CodeSoupCafe.Maui.AgentUI.Hosting;

using CodeSoupCafe.A2UI.Core.Actions;
using CodeSoupCafe.A2UI.Core.Surfaces;
using Microsoft.Extensions.Logging;

/// <summary>One user action, resolved at the gesture, on its way to run.</summary>
public sealed record ActionRequest(Surface Surface, ComponentNode Component, PreparedAction Action);

/// <summary>The app's approval flow. It sees the resolved action before anything is sent or run, so human-in-the-loop stays out of the controls.</summary>
public interface IActionGate
{
  ValueTask<bool> AllowAsync(ActionRequest request, CancellationToken cancellationToken);
}

/// <summary>Runs an action (Chain of Responsibility). Decorators wrap the session handler.</summary>
public interface IActionHandler
{
  ValueTask HandleAsync(ActionRequest request, CancellationToken cancellationToken);
}

/// <summary>Asks the gate first. A declined action is dropped and logged.</summary>
public sealed class ActionGateDecorator(IActionHandler inner, IActionGate gate, ILogger logger) : IActionHandler
{
  public async ValueTask HandleAsync(ActionRequest request, CancellationToken cancellationToken)
  {
    if (await gate.AllowAsync(request, cancellationToken))
    {
      await inner.HandleAsync(request, cancellationToken);
      return;
    }

    logger.LogInformation("[A2UI] The action gate declined the action of {ComponentId} on {SurfaceId}", request.Action.SourceComponentId, request.Action.SurfaceId);
  }
}

/// <summary>Logs each action and what it became.</summary>
public sealed class ActionDiagnosticsDecorator(IActionHandler inner, ILogger logger) : IActionHandler
{
  public ValueTask HandleAsync(ActionRequest request, CancellationToken cancellationToken)
  {
    var action = request.Action;
    var target = action.Message?.Action?.Name ?? action.LocalCall?.Name ?? action.AgentCall?.Name;
    logger.LogDebug("[A2UI] Action of {Component} {ComponentId} on {SurfaceId}: {Target}", request.Component.Component, action.SourceComponentId, action.SurfaceId, target);
    return inner.HandleAsync(request, cancellationToken);
  }
}

/// <summary>The end of the chain: runs a local call, sends an event, or calls an agent function.</summary>
internal sealed class SessionActionHandler(A2UISession session, ILogger logger) : IActionHandler
{
  public async ValueTask HandleAsync(ActionRequest request, CancellationToken cancellationToken)
  {
    var action = request.Action;
    if (action.LocalCall is { } local)
    {
      session.Processor.Actions.RunLocal(local);
    }
    else if (action.Message is { } message)
    {
      await session.SendAsync(message, cancellationToken);
    }
    else if (action.AgentCall is { } agentCall)
    {
      var (call, result) = session.Processor.CallAgentFunction(action.SurfaceId, agentCall.Name, agentCall.CatalogId, agentCall.Arguments);
      await session.SendAsync(call, cancellationToken);
      _ = ObserveAsync(agentCall, result);
    }
  }

  // Nothing waits for an action's answer; a failure is logged.
  private async Task ObserveAsync(AgentFunctionCall agentCall, Task result)
  {
    try
    {
      await result;
    }
    catch (Exception exception)
    {
      logger.LogWarning(exception, "[A2UI] The agent function {FunctionName} in {CatalogId} failed", agentCall.Name, agentCall.CatalogId);
    }
  }
}
