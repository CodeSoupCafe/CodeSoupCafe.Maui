namespace AgentUI.Sample.Chat;

/// <summary>The chat page's Shell route and its Android deep link: agentui-sample://chat/&lt;scenario id&gt;.</summary>
public static class ChatLink
{
  public const string Scheme = "agentui-sample";
  public const string Host = "chat";
  public const string Route = "Chat";
  public const string ScenarioQueryKey = "scenario";

  /// <summary>The Shell route of one scenario.</summary>
  public static string ShellRoute(string scenarioId) => $"//{Route}?{ScenarioQueryKey}={Uri.EscapeDataString(scenarioId)}";

  /// <summary>The Shell route of a deep link, or null when the link is not a chat link.</summary>
  public static string? ShellRouteOf(string link)
  {
    if (!Uri.TryCreate(link, UriKind.Absolute, out var uri)
        || !string.Equals(uri.Scheme, Scheme, StringComparison.OrdinalIgnoreCase)
        || !string.Equals(uri.Host, Host, StringComparison.OrdinalIgnoreCase))
    {
      return null;
    }

    var scenarioId = Uri.UnescapeDataString(uri.AbsolutePath.Trim('/'));
    return scenarioId.Length == 0 ? $"//{Route}" : ShellRoute(scenarioId);
  }
}
