namespace AgentUI.Sample.Showcase;

using System.Globalization;
using AgentUI.Sample.Resources.Strings;
using CodeSoupCafe.Maui.AgentUI.Hosting;

/// <summary>Asks the user before an action runs or goes to the agent, in a dialog on the main thread. The A2UI pages and the chat page share it.</summary>
public sealed class DialogActionGate : IActionGate
{
  public bool IsEnabled { get; set; } = true;

  /// <summary>When true, only functionCall actions ask; events pass with no dialog.</summary>
  public bool FunctionCallsOnly { get; init; }

  public Page? Page { get; set; }

  /// <summary>Raised when the user declines, on the main thread, so the app can tell the agent.</summary>
  public event EventHandler<ActionRequest>? Declined;

  public async ValueTask<bool> AllowAsync(ActionRequest request, CancellationToken cancellationToken)
  {
    var prepared = request.Action;
    if (!IsEnabled || Page is not { } page || (FunctionCallsOnly && prepared.Message is not null))
    {
      return true;
    }

    var what = prepared.Message?.Action?.Name ?? prepared.LocalCall?.Name ?? prepared.AgentCall?.Name ?? string.Empty;
    var details = prepared.Message?.Action?.Context.ToJsonString() ?? prepared.LocalCall?.Arguments.ToJsonString() ?? prepared.AgentCall?.Arguments.ToJsonString() ?? string.Empty;
    var text = string.Format(CultureInfo.CurrentCulture, SampleStrings.GateMessageFormat, what, details);
    return await MainThread.InvokeOnMainThreadAsync(async () =>
    {
      var allowed = await page.DisplayAlertAsync(SampleStrings.GateTitle, text, SampleStrings.AllowText, SampleStrings.DeclineText);
      if (!allowed)
      {
        Declined?.Invoke(this, request);
      }

      return allowed;
    });
  }
}
