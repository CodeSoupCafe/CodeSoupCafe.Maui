namespace AgentUI.Sample.A2UIPages;

using System.Globalization;
using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;
using CodeSoupCafe.A2UI.Core;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Catalog;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.AgentUI.Transports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>Replays the A2UI v1.0 specification's contact form through JsonlReplayA2UITransport, and lists what the renderer sends back.</summary>
public sealed class ReplayPage : ShowcasePage
{
  private const string StreamFile = "contact_form.jsonl";
  private const string SurfaceId = "contact_form_1";
  private const int EnvelopesBeforeDelete = 3;

  private readonly A2UISurfaceView surfaceView = new();
  private readonly Label messages = new() { Text = SampleStrings.NoMessages, FontSize = 11 };
  private readonly Button replayButton = new() { Text = SampleStrings.ReplayButton };
  private A2UISession? session;

  public ReplayPage()
    : base(SampleStrings.ReplayTabTitle)
  {
    replayButton.Clicked += async (_, _) => await ReplayAsync();
    SetSections(
      new Label { Text = SampleStrings.ReplayPageDescription, FontSize = 13 },
      replayButton,
      Section(SampleStrings.SurfaceTitle, SampleStrings.SurfaceDescription, surfaceView),
      Section(SampleStrings.MessagesHeader, SampleStrings.MessagesDescription, messages));
  }

  // A fresh session per replay, so a second replay starts from an empty surface. The 4th envelope deletes the surface, so the replay stops before it.
  private async Task ReplayAsync()
  {
    replayButton.IsEnabled = false;
    try
    {
      if (session is not null)
      {
        await session.DisposeAsync();
      }

      var loggerFactory = Handler?.MauiContext?.Services.GetService<ILoggerFactory>() ?? NullLoggerFactory.Instance;
      var functions = FunctionRegistry.CreateBasic(new LauncherUrlOpener(loggerFactory.CreateLogger<LauncherUrlOpener>()));
      var registry = new ComponentAdapterRegistry().AddBasicCatalog().UseCodeSoupCafeCatalog(functions);
      session = new A2UISession(new A2UIProcessor(functions), registry, loggerFactory);
      messages.Text = SampleStrings.NoMessages;
      var transport = new JsonlReplayA2UITransport(async _ => await FirstLinesAsync(EnvelopesBeforeDelete));
      session.MessageSent += (_, message) => Dispatcher.Dispatch(() => ShowMessage(message));
      surfaceView.SurfaceId = SurfaceId;
      surfaceView.Session = session;
      await session.RunAsync(transport, CancellationToken.None);
    }
    catch (Exception exception)
    {
      messages.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.ReplayFailedFormat, exception.Message);
    }
    finally
    {
      replayButton.IsEnabled = true;
    }
  }

  private static async Task<Stream> FirstLinesAsync(int count)
  {
    await using var stream = await FileSystem.OpenAppPackageFileAsync(StreamFile);
    using var reader = new StreamReader(stream);
    var lines = new List<string>();
    while (lines.Count < count && await reader.ReadLineAsync() is { } line)
    {
      lines.Add(line);
    }

    return new MemoryStream(System.Text.Encoding.UTF8.GetBytes(string.Join('\n', lines)));
  }

  private void ShowMessage(RendererToAgentEnvelope message)
  {
    var line = message.ToJson();
    messages.Text = messages.Text == SampleStrings.NoMessages ? line : messages.Text + Environment.NewLine + line;
  }
}
