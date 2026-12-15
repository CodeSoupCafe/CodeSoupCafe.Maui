using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Catalog;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Graphics.Vector;
using Microsoft.Extensions.Logging.Abstractions;

namespace CodeSoupCafe.Maui.AgentUI.Tests;

public class CodeSoupCafeCatalogTests
{
  private const string SurfaceId = "s";
  private const string CreateSurface = """{"version": "1.0", "createSurface": {"surfaceId": "s"}}""";
  private const string LibraryCatalog = "\"@catalogId\": \"codesoupcafe.maui/1.0\"";

  // The left half is the element "box". The picture is 100 x 100.
  private const string Shapes =
    "<svg xmlns=\\\"http://www.w3.org/2000/svg\\\" viewBox=\\\"0 0 100 100\\\"><rect id=\\\"box\\\" x=\\\"0\\\" y=\\\"0\\\" width=\\\"50\\\" height=\\\"100\\\" fill=\\\"#336699\\\"/></svg>";

  [Fact]
  public async Task Icon_MaterialName_DrawsWithSvgIcon()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Icon", "name": "home"}]"""));
    using var renderer = host.Render();

    var icon = renderer.RootView.Should().BeOfType<SvgIcon>().Subject;

    icon.Source.Should().Contain("viewBox=\"0 -960 960 960\"");
  }

  [Fact]
  public async Task Text_DrawsWithAMarkdownLabel_ThatPassesTapsOn()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Text", "text": "- top\n  - nested **item**"}]"""));
    using var renderer = host.Render();

    var label = renderer.RootView.Should().BeOfType<MarkdownLabel>().Subject;

    label.IsTextSelectable.Should().BeFalse();
    await label.Rendered;
    string.Concat(label.FormattedText!.Spans.Select(span => span.Text)).Should().Be("•  top\n  •  nested item");
  }

  [Fact]
  public async Task Text_SelectableFlag_MakesTheLabelSelectable()
  {
    await using var host = Host.Create(configure: registry => registry.Register(A2UIConstants.BasicCatalogId, new MarkdownTextAdapter(isTextSelectable: true)));
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Text", "text": "pick **this** up"}]"""));
    using var renderer = host.Render();

    renderer.RootView.Should().BeOfType<MarkdownLabel>().Which.IsTextSelectable.Should().BeTrue();
  }

  [Fact]
  public async Task Text_Caption_IsSmallerAndPlainTextSkipsTheSpans()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Text", "text": "Saved at four", "variant": "caption"}]"""));
    using var renderer = host.Render();

    var label = (MarkdownLabel)renderer.RootView!;

    label.FontSize.Should().Be(BasicTheme.CaptionFontSize);
    label.FormattedText.Should().BeNull();
    label.Text.Should().Be("Saved at four");
  }

  [Fact]
  public async Task Icon_SvgPath_UsesThePathBoundsAsTheViewBox()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Icon", "name": {"svgPath": "M10 10 L30 10 L30 20 Z"}}]"""));
    using var renderer = host.Render();

    ((SvgIcon)renderer.RootView!).Source.Should().Contain("viewBox=\"10 10 20 10\"");
  }

  [Fact]
  public async Task Tabs_UseACardToggleView_TitlesShowAndTheRowScrolls()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""
      [{"id": "root", "component": "Tabs", "tabs": [{"title": "One", "child": "first"}, {"title": "Two", "child": "second"}]},
       {"id": "first", "component": "Text", "text": "First"},
       {"id": "second", "component": "Text", "text": "Second"}]
      """));
    using var renderer = host.Render();

    var tabs = renderer.RootView.Should().BeOfType<ToggleTabsAdapter.ToggleTabsView>().Subject;
    tabs.ShownFit.Should().Be(ToggleTitleFit.Scroll);
    tabs.Toggle.IsTextAlwaysShown.Should().BeTrue();
    tabs.Toggle.Buttons.Select(button => button.Text).Should().Equal("One", "Two");
    tabs.Toggle.Buttons[0].IsOn.Should().BeTrue();

    tabs.Toggle.Buttons[1].Command!.Execute(null);

    tabs.SelectedIndex.Should().Be(1);
    tabs.Toggle.Buttons[1].IsOn.Should().BeTrue();
    tabs.Toggle.Buttons[0].IsOn.Should().BeFalse();
  }

  [Fact]
  public async Task ToggleTabs_IconOnEveryTab_ShrinksToIcons()
  {
    await using var host = Host.Create(ToggleTitleFit.Shrink);
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components($$"""
      [{"id": "root", "component": "ToggleTabs", {{LibraryCatalog}}, "tabs": [{"title": "Home", "icon": "home", "child": "first"}, {"title": "Mail", "icon": "mail", "child": "second"}]},
       {"id": "first", "component": "Text", "text": "First"},
       {"id": "second", "component": "Text", "text": "Second"}]
      """));
    using var renderer = host.Render();

    var tabs = (ToggleTabsAdapter.ToggleTabsView)renderer.RootView!;

    tabs.ShownFit.Should().Be(ToggleTitleFit.Shrink);
    tabs.Toggle.RoomView.Should().NotBeNull();
    tabs.Toggle.Buttons.Should().OnlyContain(button => button.Source != null && button.Source.Contains("<svg"));
  }

  [Fact]
  public async Task ToggleTabs_ATabWithoutAnIcon_KeepsItsTitlesAndScrolls()
  {
    await using var host = Host.Create(ToggleTitleFit.Shrink);
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components($$"""
      [{"id": "root", "component": "ToggleTabs", {{LibraryCatalog}}, "tabs": [{"title": "Home", "icon": "home", "child": "first"}, {"title": "Plain", "child": "first"}]},
       {"id": "first", "component": "Text", "text": "First"}]
      """));
    using var renderer = host.Render();

    var tabs = (ToggleTabsAdapter.ToggleTabsView)renderer.RootView!;

    tabs.ShownFit.Should().Be(ToggleTitleFit.Scroll);
    tabs.Toggle.IsTextAlwaysShown.Should().BeTrue();
    tabs.Toggle.Buttons[1].IconSize.Should().Be(0);
  }

  [Fact]
  public async Task ToggleTabs_ScrollPreference_Scrolls()
  {
    await using var host = Host.Create(ToggleTitleFit.Scroll);
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components($$"""
      [{"id": "root", "component": "ToggleTabs", {{LibraryCatalog}}, "tabs": [{"title": "Home", "icon": "home", "child": "first"}]},
       {"id": "first", "component": "Text", "text": "First"}]
      """));
    using var renderer = host.Render();

    ((ToggleTabsAdapter.ToggleTabsView)renderer.RootView!).ShownFit.Should().Be(ToggleTitleFit.Scroll);
  }

  [Fact]
  public async Task VectorCanvas_BindsSourceViewportSelectionMinimapAndGestures()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/canvas", $$"""{"svg": "{{Shapes}}", "viewport": {"scale": 2, "centerX": 10, "centerY": 20, "rotation": 0}, "selection": "box"}"""));
    await host.ApplyAsync(Components(Canvas("""
      "minimap": true, "gestures": ["pan", "rotate"], "maxScale": 8
      """)));
    using var renderer = host.Render();

    var canvas = renderer.RootView.Should().BeOfType<VectorCanvasAdapter.CanvasView>().Subject;

    canvas.Source.Should().StartWith("<svg");
    canvas.Viewport.State.Should().Be(new VectorViewportState(2, 10, 20, 0));
    canvas.SelectedElementId.Should().Be("box");
    canvas.ShowMinimap.Should().BeTrue();
    canvas.Viewport.MaximumScale.Should().Be(8);
    canvas.Gestures!.Select(gesture => gesture.GetType()).Should().Equal(typeof(PanGesture), typeof(RotateGesture));
  }

  [Fact]
  public async Task VectorCanvas_ViewportChange_WritesTheBoundPath()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/canvas", $$"""{"svg": "{{Shapes}}"}"""));
    await host.ApplyAsync(Components(Canvas()));
    using var renderer = host.Render();
    var canvas = (VectorCanvasAdapter.CanvasView)renderer.RootView!;

    canvas.Viewport.Apply(new VectorViewportState(3, 40, 60, 90));

    var written = host.Surface.DataModel.Get("/canvas/viewport")!.AsObject();
    written["scale"]!.GetValue<double>().Should().Be(3);
    written["centerX"]!.GetValue<double>().Should().Be(40);
    written["rotation"]!.GetValue<double>().Should().Be(90);
    canvas.Viewport.State.Should().Be(new VectorViewportState(3, 40, 60, 90));
  }

  [Fact]
  public async Task VectorCanvas_SelectionChange_WritesTheBoundPath()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/canvas", $$"""{"svg": "{{Shapes}}"}"""));
    await host.ApplyAsync(Components(Canvas()));
    using var renderer = host.Render();
    var canvas = (VectorCanvasAdapter.CanvasView)renderer.RootView!;

    canvas.SelectedElementId = "box";

    host.Surface.DataModel.Get("/canvas/selection")!.GetValue<string>().Should().Be("box");
  }

  [Fact]
  public async Task ReadOnly_VectorCanvas_PansAndZoomsWithoutWriting_AndATapSelectsNothing()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/canvas", $$"""{"svg": "{{Shapes}}", "selection": "box"}"""));
    await host.ApplyAsync(Components(Canvas()));
    using var renderer = host.Render();
    var canvas = (VectorCanvasAdapter.CanvasView)renderer.RootView!;
    var commits = new List<CodeSoupCafe.A2UI.Core.Surfaces.ValueCommittedEventArgs>();
    host.Surface.ValueCommitted += (_, commit) => commits.Add(commit);

    host.Surface.IsReadOnly = true;
    canvas.Viewport.Apply(new VectorViewportState(3, 40, 60, 0));
    canvas.SelectedElementId = "circle";
    var readOnlyGestures = canvas.Gestures!.Select(gesture => gesture.GetType()).ToArray();
    host.Surface.IsReadOnly = false;

    canvas.Viewport.State.Should().Be(new VectorViewportState(3, 40, 60, 0));
    host.Surface.DataModel.Get("/canvas/viewport").Should().BeNull();
    canvas.SelectedElementId.Should().Be("box");
    host.Surface.DataModel.Get("/canvas/selection")!.GetValue<string>().Should().Be("box");
    commits.Should().BeEmpty();
    readOnlyGestures.Should().NotContain(typeof(TapSelectGesture)).And.Contain(typeof(PanGesture)).And.Contain(typeof(PinchZoomGesture));
    canvas.Gestures.Should().BeNull();
  }

  [Fact]
  public async Task ReadOnly_AppAdapter_EventActionIsNotSent()
  {
    ComponentContext? captured = null;
    await using var host = Host.Create(configure: registry => registry.Register(A2UIConstants.BasicCatalogId, new CapturingAdapter(context => captured = context)));
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Capture", "value": {"@path": "/value"}, "action": {"event": {"name": "tapped"}}}]"""));
    using var renderer = host.Render();
    host.Surface.IsReadOnly = true;

    captured!.RunAction(BasicProperty.Action);
    captured.Write(BasicProperty.Value, JsonValue.Create("typed"));
    captured.Commit(BasicProperty.Value);

    host.Sent.Should().BeEmpty();
    host.Surface.DataModel.Get("/value").Should().BeNull();
  }

  [Fact]
  public async Task ZoomToFit_FromTheAgent_FitsTheCanvasAndAnswersTrue()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/canvas", $$"""{"svg": "{{Shapes}}"}"""));
    await host.ApplyAsync(Components(Canvas()));
    using var renderer = host.Render();
    var canvas = (VectorCanvasAdapter.CanvasView)renderer.RootView!;
    canvas.Document = await SvgVectorSource.FromMarkup(Shapes.Replace("\\\"", "\"", StringComparison.Ordinal)).LoadAsync(CancellationToken.None);
    canvas.Viewport.Apply(new VectorViewportState(4, 10, 10, 0));

    await host.ApplyAsync(CallFunction("zoomToFit", """{"surfaceId": "s", "componentId": "root"}"""));

    canvas.Viewport.State.Should().Be(new VectorViewportState(1, 50, 50, 0));
    host.FunctionResponse("call_1").Value!.GetValue<bool>().Should().BeTrue();
  }

  [Fact]
  public async Task ZoomToFit_UnknownComponent_AnswersFalse()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);

    await host.ApplyAsync(CallFunction("zoomToFit", """{"surfaceId": "s", "componentId": "missing"}"""));

    host.FunctionResponse("call_1").Value!.GetValue<bool>().Should().BeFalse();
  }

  [Fact]
  public async Task ZoomToElement_WithoutAnElementId_AnswersAnError()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/canvas", $$"""{"svg": "{{Shapes}}"}"""));
    await host.ApplyAsync(Components(Canvas()));
    using var renderer = host.Render();

    await host.ApplyAsync(CallFunction("zoomToElement", """{"surfaceId": "s", "componentId": "root"}"""));

    host.FunctionResponse("call_1").Error.Should().NotBeNull();
  }

  [Fact]
  public async Task GestureContext_AddsValuesToTheEventContext_TheAgentKeysWin()
  {
    ComponentContext? captured = null;
    await using var host = Host.Create(configure: registry => registry.Register(A2UIConstants.BasicCatalogId, new CapturingAdapter(context => captured = context)));
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""
      [{"id": "root", "component": "Capture", "action": {"event": {"name": "tapped", "context": {"elementId": "agent"}}}}]
      """));
    using var renderer = host.Render();

    captured!.RunAction(BasicProperty.Action, new Dictionary<string, JsonNode?> { ["elementId"] = "box", ["pictureX"] = 12.5 });
    await host.WaitForSentAsync();

    var context = host.Sent.Single(message => message.Action is not null).Action!.Context;
    context["elementId"]!.GetValue<string>().Should().Be("agent");
    context["pictureX"]!.GetValue<double>().Should().Be(12.5);
  }

  [Fact]
  public async Task CatalogSchema_ListsTheLibraryComponentsAndFunctions()
  {
    await using var host = Host.Create();

    var schema = host.Session.CatalogSchema(CodeSoupCafeCatalog.CatalogId);
    var capabilities = host.Session.Capabilities(agentAcceptsInlineCatalogs: true).ToJsonString();

    schema["components"]!.AsObject().Select(entry => entry.Key).Should().BeEquivalentTo(["VectorCanvas", "ToggleTabs", "Calendar", "Chip", "Stepper", "ProgressBar", "Loading", "Table", "CardStrip"]);
    schema["functions"]!.AsObject().Select(entry => entry.Key).Should().BeEquivalentTo(["zoomToFit", "zoomToElement", "zoomToRect"]);
    schema.ToJsonString().Should().Contain("https://a2ui.org/specification/v1_0/common_types.json#");
    capabilities.Should().Contain(CodeSoupCafeCatalog.CatalogId).And.Contain(A2UIConstants.BasicCatalogId);
  }

  [Fact]
  public async Task DecoderDefinitions_HoldEveryRegisteredComponent_AndNoExternalReference()
  {
    await using var host = Host.Create();

    var definitions = host.Session.DecoderDefinitions();

    var components = definitions["anyComponent"]!["anyOf"]!.AsArray().Select(item => item!["$ref"]!.GetValue<string>()["#/$defs/".Length..]).ToArray();
    components.Should().HaveCount(27).And.Contain(["Text", "Button", "VectorCanvas", "Calendar", "Chip", "Stepper", "ProgressBar", "Loading", "ToggleTabs", "Table", "CardStrip"]);
    definitions.ToJsonString().Should().NotContain("common_types.json");
  }

  private static string Canvas(string extraProperties = "") =>
    $$"""
    [{"id": "root", "component": "VectorCanvas", {{LibraryCatalog}},
      "source": {"@path": "/canvas/svg"}, "viewport": {"@path": "/canvas/viewport"}, "selectedElementId": {"@path": "/canvas/selection"}
      {{(extraProperties.Length > 0 ? "," + extraProperties : string.Empty)}}}]
    """;

  private static string Components(string componentsJson) =>
    $$$"""{"version": "1.0", "updateComponents": {"surfaceId": "s", "components": {{{componentsJson}}}}}""";

  private static string Model(string path, string valueJson) =>
    $$$"""{"version": "1.0", "updateDataModel": {"surfaceId": "s", "path": "{{{path}}}", "value": {{{valueJson}}}}}""";

  private static string CallFunction(string name, string argumentsJson) =>
    $$$$"""{"version": "1.0", "callRendererFunction": {"functionCallId": "call_1", "callFunction": {"@call": "{{{{name}}}}", "catalogId": "codesoupcafe.maui/1.0", "args": {{{{argumentsJson}}}}}}}""";

  // Hands its context to the test, so the test can run the action as a gesture would.
  private sealed class CapturingAdapter(Action<ComponentContext> capture) : ComponentAdapter<ContentView>
  {
    public override string ComponentName => "Capture";

    protected override ContentView CreateView(ComponentContext context)
    {
      capture(context);
      return new ContentView();
    }

    protected override void UpdateView(ContentView view, ComponentContext context)
    {
    }
  }

  private sealed class Host : IAsyncDisposable
  {
    private readonly SemaphoreSlim sentSignal = new(0);

    // A canvas load ends on another thread, so it is held until the test body is done.
    private readonly GatedVectorSourceResolver sourceResolver = new();

    private Host(ToggleTitleFit titleFit, Action<IComponentAdapterRegistry>? configure)
    {
      var functions = FunctionRegistry.CreateBasic();
      var options = new CodeSoupCafeCatalogOptions { TitleFit = () => titleFit, SourceResolver = sourceResolver };
      var registry = new ComponentAdapterRegistry().AddBasicCatalog().UseCodeSoupCafeCatalog(functions, options);
      configure?.Invoke(registry);
      Processor = new A2UIProcessor(functions);
      Session = new A2UISession(Processor, registry);
      Session.MessageSent += (_, message) =>
      {
        lock (Sent)
        {
          Sent.Add(message);
        }

        sentSignal.Release();
      };
    }

    public A2UIProcessor Processor { get; }

    public A2UISession Session { get; }

    public List<RendererToAgentEnvelope> Sent { get; } = [];

    public CodeSoupCafe.A2UI.Core.Surfaces.Surface Surface => Processor.Surfaces.TryGet(SurfaceId, out var surface) ? surface : throw new InvalidOperationException("No surface yet.");

    public static Host Create(ToggleTitleFit titleFit = ToggleTitleFit.Shrink, Action<IComponentAdapterRegistry>? configure = null) => new(titleFit, configure);

    public Task ApplyAsync(string json) => Session.ApplyAsync(AgentToRendererEnvelope.Parse(json));

    public RendererFunctionResponseMessage FunctionResponse(string functionCallId)
    {
      lock (Sent)
      {
        return Sent.Select(message => message.RendererFunctionResponse).OfType<RendererFunctionResponseMessage>().Single(response => response.FunctionCallId == functionCallId);
      }
    }

    // An action goes to the agent on a task, so the test waits for the send, not for a time.
    public Task WaitForSentAsync() => sentSignal.WaitAsync();

    // No dispatcher: each change flushes at once on the thread that made it.
    public SurfaceRenderer Render() => new(Session, Surface, null, NullLogger.Instance);

    public ValueTask DisposeAsync()
    {
      sourceResolver.Open();
      return Session.DisposeAsync();
    }
  }
}
