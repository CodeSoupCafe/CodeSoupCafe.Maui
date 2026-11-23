namespace CodeSoupCafe.Maui.AgentUI.Hosting;

using CodeSoupCafe.A2UI.Core.Functions;
using Microsoft.Extensions.Logging;

/// <summary>Opens openUrl targets with the MAUI Launcher. Core already allows only http and https.</summary>
public sealed class LauncherUrlOpener(ILogger logger) : IUrlOpener
{
  public void Open(Uri url) => _ = OpenAsync(url);

  private async Task OpenAsync(Uri url)
  {
    try
    {
      await Launcher.Default.OpenAsync(url);
    }
    catch (Exception exception)
    {
      logger.LogError(exception, "[A2UI] The system could not open {Url}", url);
    }
  }
}
