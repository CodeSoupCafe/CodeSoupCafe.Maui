using CodeSoupCafe.A2UI.Core;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Catalog;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace CodeSoupCafe.Maui.AgentUI.Tests;

public class SampleStreamTests
{
  private static readonly string StreamFolder = Path.Combine(AppContext.BaseDirectory, "SampleStreams");

  // The library catalog stream has a calendar, and the calendar package needs a dispatcher.
  public SampleStreamTests() => CodeSoupCafe.Maui.Tests.InlineDispatcher.Install();

  public static TheoryData<string> Streams()
  {
    var data = new TheoryData<string>();
    foreach (var file in Directory.EnumerateFiles(StreamFolder, "*.jsonl").Order(StringComparer.Ordinal))
    {
      data.Add(Path.GetFileName(file));
    }

    return data;
  }

  [Fact]
  public void EverySamplePageStreamIsHere() =>
    Directory.EnumerateFiles(StreamFolder, "*.jsonl").Select(Path.GetFileName).Should().Contain(["basic_catalog.jsonl", "functions.jsonl", "binding.jsonl", "actions.jsonl", "accessibility.jsonl", "library_catalog.jsonl"]);

  [Theory]
  [MemberData(nameof(Streams))]
  public async Task Stream_RendersEveryComponentWithNoError(string file)
  {
    var functions = FunctionRegistry.CreateBasic();
    var registry = new ComponentAdapterRegistry().AddBasicCatalog().UseCodeSoupCafeCatalog(functions);
    var processor = new A2UIProcessor(functions);
    await using var session = new A2UISession(processor, registry);
    var sent = new List<RendererToAgentEnvelope>();
    session.MessageSent += (_, message) =>
    {
      lock (sent)
      {
        sent.Add(message);
      }
    };

    string? surfaceId = null;
    foreach (var line in await File.ReadAllLinesAsync(Path.Combine(StreamFolder, file)))
    {
      if (string.IsNullOrWhiteSpace(line))
      {
        continue;
      }

      var envelope = AgentToRendererEnvelope.Parse(line);
      surfaceId ??= envelope.CreateSurface?.SurfaceId;
      await session.ApplyAsync(envelope);
    }

    processor.Surfaces.TryGet(surfaceId!, out var surface).Should().BeTrue();
    using var renderer = new SurfaceRenderer(session, surface, null, NullLogger.Instance);

    renderer.RootView.Should().NotBeNull();
    renderer.RenderedViews.Values.Should().NotContain(view => view.GetType().Name.Contains("Placeholder"));
    lock (sent)
    {
      sent.Where(message => message.Error is not null).Select(message => message.ToJson()).Should().BeEmpty();
    }
  }
}
