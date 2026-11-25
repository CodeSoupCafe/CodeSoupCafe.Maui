using System.Text;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Catalog;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.AgentUI.Transports;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Maui.Controls.Shapes;

namespace CodeSoupCafe.Maui.AgentUI.Tests;

public class SurfaceRendererTests
{
  private const string SurfaceId = "s";
  private const string ContactFormSurfaceId = "contact_form_1";
  private static readonly string ContactFormPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "contact_form.jsonl");

  [Fact]
  public async Task ContactFormReplay_BuildsEveryComponentAndBindsTheData()
  {
    await using var host = Host.Create();
    var transport = ReplayOf(File.ReadAllLines(ContactFormPath).Take(3));

    await host.Session.RunAsync(transport, CancellationToken.None);
    using var renderer = host.Render(ContactFormSurfaceId);

    var views = renderer.RenderedViews;
    renderer.RootView.Should().BeOfType<Border>();
    views.Should().HaveCount(25);
    ((TextFieldAdapter.TextFieldView)views["first_name_field"]).Input!.Text.Should().Be("John");
    ((CheckBoxAdapter.CheckBoxRow)views["newsletter_checkbox"]).Box.IsChecked.Should().BeTrue();
    ((ChoicePickerAdapter.ChoicePickerView)views["pref_picker"]).Selected.Should().BeEquivalentTo(["email"]);
    ((Microsoft.Maui.Controls.Shapes.Path)views["header_icon"]).Data.Should().NotBeNull();
    var header = (Label)views["header_text"];
    TextOf(header).Should().Be("Contact Us");
    header.FormattedText.Spans[0].FontAttributes.Should().Be(FontAttributes.Bold);
    transport.SentMessages.Should().BeEmpty();
  }

  [Fact]
  public async Task BasicText_KeepsNestedItemsAndEntities_OnAStockLabel()
  {
    await using var host = Host.Create();
    await host.ApplyAsync("""{"version": "1.0", "createSurface": {"surfaceId": "s"}}""");
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Text", "text": "- fish &amp; chips\n  - peas"}]"""));
    using var renderer = host.Render("s");

    var label = renderer.RootView.Should().BeOfType<Label>().Subject;

    TextOf(label).Should().Be("•  fish &amp; chips\n  •  peas");
  }

  [Fact]
  public async Task ContactFormReplay_NoFlexLayoutIsADirectChildOfAnother()
  {
    await using var host = Host.Create();
    await host.Session.RunAsync(ReplayOf(File.ReadAllLines(ContactFormPath).Take(3)), CancellationToken.None);
    using var renderer = host.Render(ContactFormSurfaceId);

    var flexes = renderer.RenderedViews.Values.OfType<FlexAdapter.FlexView>().Select(view => view.Flex).ToArray();

    flexes.Should().HaveCount(8);
    flexes.SelectMany(flex => flex.Children).Should().NotContain(child => child is FlexLayout);
  }

  [Fact]
  public async Task ContactFormReplay_SendMessage_SendsTheActionWithAFormattedTime()
  {
    await using var host = Host.Create();
    await host.Session.RunAsync(ReplayOf(File.ReadAllLines(ContactFormPath).Take(3)), CancellationToken.None);
    using var renderer = host.Render(ContactFormSurfaceId);

    ((ButtonAdapter.ButtonView)renderer.RenderedViews["submit_button"]).Activate();

    var action = host.Sent.Should().ContainSingle().Which.Action!;
    action.Name.Should().Be("submitContactForm");
    action.Context["rendererTime"]!.GetValue<string>().Should().Contain("2026");
    action.Context["isNewsletterSubscribed"]!.GetValue<bool>().Should().BeTrue();
  }

  [Fact]
  public async Task ContactFormReplay_BadEmail_ShowsTheCheckMessageUntilFixed()
  {
    await using var host = Host.Create();
    await host.Session.RunAsync(ReplayOf(File.ReadAllLines(ContactFormPath).Take(3)), CancellationToken.None);
    using var renderer = host.Render(ContactFormSurfaceId);
    var email = (TextFieldAdapter.TextFieldView)renderer.RenderedViews["email_field"];
    var initiallyVisible = email.Message.IsVisible;

    email.Input!.Text = "not an email";
    var badMessage = email.Message.Text;
    email.Input.Text = "ada@example.com";

    initiallyVisible.Should().BeFalse();
    badMessage.Should().Be("Please enter a valid email address.");
    email.Message.IsVisible.Should().BeFalse();
  }

  [Fact]
  public async Task ButtonChecks_DisableTheButtonUntilTheDataPasses()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Button", "child": "label", "action": {"event": {"name": "go"}}, "@checks": [{"condition": {"@call": "required", "args": {"value": {"@path": "/name"}}}}]}, {"id": "label", "component": "Text", "text": "Go"}]"""));
    using var renderer = host.Render(SurfaceId);
    var button = (ButtonAdapter.ButtonView)renderer.RootView!;

    button.Activate();
    var enabledBefore = button.IsEnabled;
    await host.ApplyAsync(Data("/name", "\"Ada\""));
    button.Activate();

    enabledBefore.Should().BeFalse();
    button.IsEnabled.Should().BeTrue();
    host.Sent.Should().ContainSingle().Which.Action!.Name.Should().Be("go");
  }

  [Fact]
  public async Task Capabilities_ListTheBasicCatalogAndSendAppCatalogsInline()
  {
    const string AppCatalogId = "https://example.com/catalogs/app.json";
    await using var host = Host.Create(registry => registry.Register(AppCatalogId, new ChartAdapter()));

    var withoutInline = host.Session.Capabilities(agentAcceptsInlineCatalogs: false);
    var withInline = host.Session.Capabilities(agentAcceptsInlineCatalogs: true);

    withoutInline["1.0"]!["supportedCatalogIds"]!.AsArray().Select(id => id!.GetValue<string>()).Should().BeEquivalentTo([A2UIConstants.BasicCatalogId, AppCatalogId]);
    withoutInline["1.0"]!["inlineCatalogs"].Should().BeNull();
    var inline = withInline["1.0"]!["inlineCatalogs"]!.AsArray().Should().ContainSingle().Subject!;
    inline["catalogId"]!.GetValue<string>().Should().Be(AppCatalogId);
    inline["components"]!["Chart"]!["properties"]!["component"]!["const"]!.GetValue<string>().Should().Be("Chart");
  }

  [Fact]
  public async Task AppComponentWithoutASchema_FailsWhenTheCatalogIsWritten()
  {
    await using var host = Host.Create(registry => registry.Register("app", new NoSchemaAdapter()));

    var write = () => host.Session.CatalogSchema("app");

    write.Should().Throw<InvalidOperationException>().WithMessage("*Gauge*Schema*");
  }

  [Fact]
  public async Task ActionGate_SeesTheResolvedActionAndCanDeclineIt()
  {
    var gate = new ScriptedGate(allow: false);
    await using var host = Host.Create(actionGate: gate);
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Button", "child": "label", "action": {"event": {"name": "pay", "context": {"amount": {"@path": "/amount"}}}}}, {"id": "label", "component": "Text", "text": "Pay"}]"""));
    await host.ApplyAsync(Data("/amount", "12"));
    using var renderer = host.Render(SurfaceId);
    var button = (ButtonAdapter.ButtonView)renderer.RootView!;

    button.Activate();
    await gate.Asked.Task;
    var sentWhileDeclined = host.Sent.Count;
    gate.Allow = true;
    gate.Reset();
    button.Activate();
    await gate.Asked.Task;

    gate.LastRequest!.Action.Message!.Action!.Context["amount"]!.GetValue<double>().Should().Be(12);
    sentWhileDeclined.Should().Be(0);
    host.Sent.Should().ContainSingle().Which.Action!.Name.Should().Be("pay");
  }

  [Fact]
  public async Task FunctionCallWithoutALocalFunction_GoesToTheAgentWithTheResolvedCatalog()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Button", "child": "label", "action": {"functionCall": {"@call": "verifyProvider", "args": {"providerId": {"@path": "/id"}}}}}, {"id": "label", "component": "Text", "text": "Verify"}]"""));
    await host.ApplyAsync(Data("/id", "\"PRV-102\""));
    using var renderer = host.Render(SurfaceId);

    ((ButtonAdapter.ButtonView)renderer.RootView!).Activate();

    var call = host.Sent.Should().ContainSingle().Which.CallAgentFunction!;
    call.SurfaceId.Should().Be(SurfaceId);
    call.CallFunction.Call.Should().Be("verifyProvider");
    call.CallFunction.CatalogId.Should().Be(A2UIConstants.BasicCatalogId);
    call.CallFunction.Args!["providerId"]!.GetValue<string>().Should().Be("PRV-102");
  }

  [Fact]
  public async Task Accessibility_ExplicitLabelOverridesTheInferredOneAndGoesAwayWhenRemoved()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Button", "child": "label", "action": {"event": {"name": "go"}}, "@accessibility": {"label": "Send Form", "description": {"@path": "/hint"}}}, {"id": "label", "component": "Text", "text": "Submit"}]"""));
    await host.ApplyAsync(Data("/hint", "\"Sends the form to the agent\""));
    using var renderer = host.Render(SurfaceId);
    var button = renderer.RootView!;
    var explicitLabel = SemanticProperties.GetDescription(button);
    var hint = SemanticProperties.GetHint(button);

    await host.ApplyAsync(Components("""[{"id": "root", "component": "Button", "child": "label", "action": {"event": {"name": "go"}}}]"""));

    explicitLabel.Should().Be("Send Form");
    hint.Should().Be("Sends the form to the agent");
    SemanticProperties.GetDescription(button).Should().Be("Submit");
    SemanticProperties.GetHint(button).Should().BeNull();
  }

  [Fact]
  public async Task Accessibility_HiddenTakesTheViewOutOfTheTree()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Text", "text": "Decor", "@accessibility": {"hidden": {"@path": "/hide"}}}]"""));
    await host.ApplyAsync(Data("/hide", "true"));
    using var renderer = host.Render(SurfaceId);

    AutomationProperties.GetIsInAccessibleTree(renderer.RootView!).Should().BeFalse();
    AutomationProperties.GetExcludedWithChildren(renderer.RootView!).Should().BeTrue();
  }

  [Fact]
  public async Task Accessibility_HiddenFalseKeepsThePlatformDefault()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Column", "children": [], "@accessibility": {"hidden": false}}]"""));

    using var renderer = host.Render(SurfaceId);

    renderer.RootView!.IsSet(AutomationProperties.IsInAccessibleTreeProperty).Should().BeFalse();
    renderer.RootView.IsSet(AutomationProperties.ExcludedWithChildrenProperty).Should().BeFalse();
  }

  [Fact]
  public async Task Accessibility_LiveRegionAnnouncesChangesButNotTheFirstRender()
  {
    var announced = new List<string>();
    await using var host = Host.Create(announce: announced.Add);
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Text", "text": {"@path": "/status"}, "@accessibility": {"live": "polite"}}]"""));
    await host.ApplyAsync(Data("/status", "\"Saving\""));
    using var renderer = host.Render(SurfaceId);

    await host.ApplyAsync(Data("/status", "\"Saved\""));

    announced.Should().Equal("Saved");
  }

  [Fact]
  public async Task Decorators_WrapInTheOrderTheyAreAdded()
  {
    var calls = new List<string>();
    await using var host = Host.Create(registry => registry
      .AddDecorator(inner => new RecordingDecorator(inner, "first", calls))
      .AddDecorator(inner => new RecordingDecorator(inner, "second", calls)));
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Text", "text": "Hi"}]"""));

    using var renderer = host.Render(SurfaceId);

    calls.Should().Equal("second", "first");
    host.Session.Registry.Registered.Should().OnlyContain(entry => entry.Adapter is RecordingDecorator);
  }

  [Fact]
  public async Task ContactFormReplay_ToTheEnd_DeletesTheSurface()
  {
    await using var host = Host.Create();
    var transport = ReplayOf(File.ReadAllLines(ContactFormPath));

    await host.Session.RunAsync(transport, CancellationToken.None);

    host.Processor.Surfaces.TryGet(ContactFormSurfaceId, out _).Should().BeFalse();
    transport.SentMessages.Should().BeEmpty();
  }

  [Fact]
  public async Task ReplayOfABadLine_StopsWithTheLineNumber()
  {
    await using var host = Host.Create();
    var transport = ReplayOf([CreateSurface, "{\"version\": \"1.0\"}"]);

    var replay = () => host.Session.RunAsync(transport, CancellationToken.None);

    (await replay.Should().ThrowAsync<InvalidDataException>()).WithMessage("Line 2*");
  }

  [Fact]
  public async Task ComponentsBeforeRoot_DrawOnceRootArrives()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    using var renderer = host.Render(SurfaceId);

    await host.ApplyAsync(Components("""[{"id": "greeting", "component": "Text", "text": "Hi"}]"""));
    var beforeRoot = renderer.RootView;
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Column", "children": ["greeting"]}]"""));

    beforeRoot.Should().BeNull();
    var column = renderer.RootView.Should().BeOfType<FlexAdapter.FlexView>().Subject.Flex;
    column.Children.Should().ContainSingle().Which.Should().BeOfType<Label>();
  }

  [Fact]
  public async Task MissingChild_IsAPlaceholderUntilItArrives()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Column", "children": ["first", "second"]}, {"id": "first", "component": "Text", "text": "One"}]"""));
    using var renderer = host.Render(SurfaceId);
    var rootView = renderer.RootView!;
    var column = ((FlexAdapter.FlexView)rootView).Flex;
    var placeholder = column.Children[1];

    await host.ApplyAsync(Components("""[{"id": "second", "component": "Text", "text": "Two"}]"""));

    placeholder.Should().BeOfType<Border>();
    renderer.RootView.Should().BeSameAs(rootView);
    TextOf((Label)column.Children[1]).Should().Be("Two");
  }

  [Fact]
  public async Task DataPatch_UpdatesTheBoundViewInPlace()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Column", "children": ["name", "fixed"]}, {"id": "name", "component": "Text", "text": {"@path": "/user/name"}}, {"id": "fixed", "component": "Text", "text": "Static"}]"""));
    await host.ApplyAsync(Data("/user/name", "\"Ada\""));
    using var renderer = host.Render(SurfaceId);
    var nameLabel = (Label)renderer.RenderedViews["name"];
    var fixedLabel = (Label)renderer.RenderedViews["fixed"];

    await host.ApplyAsync(Data("/user/name", "\"Grace\""));

    TextOf(nameLabel).Should().Be("Grace");
    renderer.RenderedViews["name"].Should().BeSameAs(nameLabel);
    renderer.RenderedViews["fixed"].Should().BeSameAs(fixedLabel);
  }

  [Fact]
  public async Task Template_DrawsOneInstancePerItem()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "List", "children": {"path": "/items", "componentId": "row"}}, {"id": "row", "component": "Text", "text": {"@path": "name"}}]"""));
    await host.ApplyAsync(Data("/items", """[{"name": "A"}, {"name": "B"}]"""));
    using var renderer = host.Render(SurfaceId);

    await host.ApplyAsync(Data("/items/2", """{"name": "C"}"""));

    var stack = (StackLayout)((ScrollView)renderer.RootView!).Content;
    stack.Children.Cast<Label>().Select(TextOf).Should().Equal("A", "B", "C");
  }

  [Fact]
  public async Task TypedText_WritesTheBoundPath()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "TextField", "label": "First", "value": {"@path": "/contact/firstName"}}]"""));
    using var renderer = host.Render(SurfaceId);

    ((TextFieldAdapter.TextFieldView)renderer.RootView!).Input!.Text = "Ann";

    host.Surface.DataModel.Get("/contact/firstName")!.GetValue<string>().Should().Be("Ann");
  }

  [Fact]
  public async Task SliderWithSteps_SnapsAndWritesTheValue()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Slider", "min": 0, "max": 10, "steps": 5, "value": {"@path": "/level"}}]"""));
    using var renderer = host.Render(SurfaceId);

    ((SliderAdapter.SliderField)renderer.RootView!).Control.Value = 3.1;

    host.Surface.DataModel.Get("/level")!.GetValue<double>().Should().Be(4);
  }

  [Fact]
  public async Task DateOnlyInput_WritesAnIsoDate()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "DateTimeInput", "enableDate": true, "value": {"@path": "/when"}}]"""));
    using var renderer = host.Render(SurfaceId);
    var view = (DateTimeInputAdapter.DateTimeInputView)renderer.RootView!;

    view.DateControl.Date = new DateTime(2026, 3, 4);

    view.ShowsTime.Should().BeFalse();
    host.Surface.DataModel.Get("/when")!.GetValue<string>().Should().Be("2026-03-04");
  }

  [Fact]
  public async Task TextField_CommitsOnEnter_NotOnEachKey()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "TextField", "value": {"@path": "/name"}}]"""));
    using var renderer = host.Render(SurfaceId);
    var commits = Commits(host.Surface);
    var entry = (Entry)((TextFieldAdapter.TextFieldView)renderer.RootView!).Input!;

    entry.Text = "A";
    entry.Text = "Ada";
    commits.Should().BeEmpty();
    entry.SendCompleted();

    var commit = commits.Should().ContainSingle().Subject;
    commit.Path.Should().Be("/name");
    commit.ComponentId.Should().Be("root");
    commit.Value!.GetValue<string>().Should().Be("Ada");
  }

  [Fact]
  public async Task TextField_EachKeyNamesItsInstance_AndTheSaveStateShowsUnderTheField()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "TextField", "value": {"@path": "/name"}}]"""));
    using var renderer = host.Render(SurfaceId);
    var edits = new List<CodeSoupCafe.A2UI.Core.Surfaces.UserValueWrittenEventArgs>();
    host.Surface.UserValueWritten += (_, edit) => edits.Add(edit);
    var view = (TextFieldAdapter.TextFieldView)renderer.RootView!;
    view.SaveState.IsVisible.Should().BeFalse();

    ((Entry)view.Input!).Text = "A";
    ((Entry)view.Input!).Text = "Ad";

    edits.Should().HaveCount(2).And.OnlyContain(edit => edit.EditorKey == "root" && edit.Path == "/name" && !edit.IsViewState);
    host.Surface.SetSaveState(["root"], CodeSoupCafe.A2UI.Core.Surfaces.SurfaceSaveState.Saving);
    view.SaveState.IsVisible.Should().BeTrue();
    view.SaveState.Spinner.IsRunning.Should().BeTrue();
    host.Surface.SetSaveState(["root"], CodeSoupCafe.A2UI.Core.Surfaces.SurfaceSaveState.Saved);
    view.SaveState.Spinner.IsRunning.Should().BeFalse();
    view.SaveState.Caption.Text.Should().Be(CodeSoupCafe.Maui.Infrastructure.Resources.GlobalStrings.SaveStateSaved);
  }

  [Fact]
  public async Task TemplateRowEdit_ShowsTheSaveStateOnlyUnderThatRow()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Data("/items", """[{"done": false}, {"done": false}]"""));
    await host.ApplyAsync(Components(
      """
      [{"id": "root", "component": "List", "children": {"path": "/items", "componentId": "row"}},
       {"id": "row", "component": "CheckBox", "label": "Item", "value": {"@path": "done"}}]
      """));
    using var renderer = host.Render(SurfaceId);
    string? editorKey = null;
    host.Surface.UserValueWritten += (_, edit) => editorKey = edit.EditorKey;
    var rows = DescendantsOf(renderer.RootView!).OfType<CheckBoxAdapter.CheckBoxRow>().ToArray();
    rows.Should().HaveCount(2);

    rows[1].Box.IsChecked = true;
    host.Surface.SetSaveState([editorKey!], CodeSoupCafe.A2UI.Core.Surfaces.SurfaceSaveState.Saving);

    rows[0].SaveState.IsVisible.Should().BeFalse();
    rows[1].SaveState.IsVisible.Should().BeTrue();
  }

  [Fact]
  public async Task CheckBoxTap_CommitsOnce()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "CheckBox", "label": "Done", "value": {"@path": "/done"}}]"""));
    using var renderer = host.Render(SurfaceId);
    var commits = Commits(host.Surface);

    ((CheckBoxAdapter.CheckBoxRow)renderer.RootView!).Box.IsChecked = true;

    commits.Should().ContainSingle().Which.Value!.GetValue<bool>().Should().BeTrue();
  }

  [Fact]
  public async Task AgentDataUpdate_ShowsInTheControl_WithNoCommit()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "CheckBox", "label": "Done", "value": {"@path": "/done"}}]"""));
    using var renderer = host.Render(SurfaceId);
    var commits = Commits(host.Surface);

    await host.ApplyAsync(Data("/done", "true"));

    ((CheckBoxAdapter.CheckBoxRow)renderer.RootView!).Box.IsChecked.Should().BeTrue();
    commits.Should().BeEmpty();
  }

  [Fact]
  public async Task SliderDrag_CommitsOnRelease_Only()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Slider", "min": 0, "max": 10, "value": {"@path": "/level"}}]"""));
    using var renderer = host.Render(SurfaceId);
    var commits = Commits(host.Surface);
    var slider = ((SliderAdapter.SliderField)renderer.RootView!).Control;

    ((Microsoft.Maui.ISlider)slider).DragStarted();
    slider.Value = 2;
    slider.Value = 7;
    commits.Should().BeEmpty();
    ((Microsoft.Maui.ISlider)slider).DragCompleted();

    commits.Should().ContainSingle().Which.Value!.GetValue<double>().Should().Be(7);
  }

  [Fact]
  public async Task SliderChange_WithNoDrag_CommitsAtOnce()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Slider", "min": 0, "max": 10, "value": {"@path": "/level"}}]"""));
    using var renderer = host.Render(SurfaceId);
    var commits = Commits(host.Surface);

    ((SliderAdapter.SliderField)renderer.RootView!).Control.Value = 3;

    commits.Should().ContainSingle().Which.Value!.GetValue<double>().Should().Be(3);
  }

  [Fact]
  public async Task DatePick_Commits()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "DateTimeInput", "enableDate": true, "value": {"@path": "/when"}}]"""));
    using var renderer = host.Render(SurfaceId);
    var commits = Commits(host.Surface);

    ((DateTimeInputAdapter.DateTimeInputView)renderer.RootView!).DateControl.Date = new DateTime(2026, 3, 4);

    commits.Should().ContainSingle().Which.Value!.GetValue<string>().Should().Be("2026-03-04");
  }

  [Fact]
  public async Task TemplateRowEdit_CommitsTheItemPath()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Data("/tasks", """[{"id": "a", "done": false}, {"id": "b", "done": false}]"""));
    await host.ApplyAsync(Components("""[{"id": "root", "component": "List", "children": {"path": "/tasks", "componentId": "row"}}, {"id": "row", "component": "CheckBox", "label": "Done", "value": {"@path": "done"}}]"""));
    using var renderer = host.Render(SurfaceId);
    var commits = Commits(host.Surface);
    var rows = ((StackLayout)((ScrollView)renderer.RootView!).Content).Children.Cast<CheckBoxAdapter.CheckBoxRow>().ToArray();

    rows[1].Box.IsChecked = true;

    commits.Should().ContainSingle().Which.Path.Should().Be("/tasks/1/done");
  }

  [Fact]
  public async Task ButtonTap_SendsTheActionWithItsResolvedContext()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Button", "child": "label", "action": {"event": {"name": "submit", "context": {"name": {"@path": "/name"}}}}}, {"id": "label", "component": "Text", "text": "Send"}]"""));
    await host.ApplyAsync(Data("/name", "\"Ada\""));
    using var renderer = host.Render(SurfaceId);

    ((ButtonAdapter.ButtonView)renderer.RootView!).Activate();

    var action = host.Sent.Should().ContainSingle().Which.Action!;
    action.Name.Should().Be("submit");
    action.SourceComponentId.Should().Be("root");
    action.Context["name"]!.GetValue<string>().Should().Be("Ada");
  }

  [Fact]
  public async Task ReadOnly_TextField_KeepsItsText_IsReadOnly_AndCommitsNothing()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Data("/name", "\"Ada\""));
    await host.ApplyAsync(Components("""[{"id": "root", "component": "TextField", "label": "Name", "value": {"@path": "/name"}}]"""));
    using var renderer = host.Render(SurfaceId);
    var commits = Commits(host.Surface);
    var entry = (Entry)((TextFieldAdapter.TextFieldView)renderer.RootView!).Input!;

    host.Surface.IsReadOnly = true;
    entry.Text = "Bob";
    entry.SendCompleted();

    entry.IsReadOnly.Should().BeTrue();
    entry.Text.Should().Be("Ada");
    host.Surface.DataModel.Get("/name")!.GetValue<string>().Should().Be("Ada");
    commits.Should().BeEmpty();
    SemanticProperties.GetHint(entry).Should().Be("Read only");
  }

  [Fact]
  public async Task ReadOnly_TwoWayInputs_TakeNoInput_WriteNothing_AndCommitNothing()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Data("/", """{"done": false, "level": 2, "when": "2026-01-02", "picked": ["a"]}"""));
    await host.ApplyAsync(Components("""
      [{"id": "root", "component": "Column", "children": ["done", "level", "when", "picked"]},
       {"id": "done", "component": "CheckBox", "label": "Done", "value": {"@path": "/done"}},
       {"id": "level", "component": "Slider", "min": 0, "max": 10, "value": {"@path": "/level"}},
       {"id": "when", "component": "DateTimeInput", "enableDate": true, "value": {"@path": "/when"}},
       {"id": "picked", "component": "ChoicePicker", "variant": "multipleSelection", "options": [{"label": "A", "value": "a"}, {"label": "B", "value": "b"}], "value": {"@path": "/picked"}}]
      """));
    using var renderer = host.Render(SurfaceId);
    var commits = Commits(host.Surface);
    var views = renderer.RenderedViews;
    var checkBox = (CheckBoxAdapter.CheckBoxRow)views["done"];
    var slider = (SliderAdapter.SliderField)views["level"];
    var date = (DateTimeInputAdapter.DateTimeInputView)views["when"];
    var picker = (ChoicePickerAdapter.ChoicePickerView)views["picked"];

    host.Surface.IsReadOnly = true;
    checkBox.Box.IsChecked = true;
    slider.Control.Value = 7;
    date.DateControl.Date = new DateTime(2026, 3, 4);
    DescendantsOf(picker).OfType<CheckBox>().Last().IsChecked = true;

    commits.Should().BeEmpty();
    JsonNode.DeepEquals(host.Surface.DataModel.Get("/"), JsonNode.Parse("""{"done": false, "level": 2, "when": "2026-01-02", "picked": ["a"]}""")).Should().BeTrue();
    checkBox.Box.IsChecked.Should().BeFalse();
    slider.Control.Value.Should().Be(2);
    date.DateControl.Date.Should().Be(new DateTime(2026, 1, 2));
    picker.Selected.Should().Equal("a");
    new View[] { checkBox, slider, date }.Should().OnlyContain(view => view.InputTransparent);
    SemanticProperties.GetHint(checkBox).Should().Be("Read only");
  }

  [Fact]
  public async Task ReadOnly_Button_IsDisabledAndSendsNoAction()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Button", "child": "label", "action": {"event": {"name": "submit"}}}, {"id": "label", "component": "Text", "text": "Send"}]"""));
    using var renderer = host.Render(SurfaceId);
    var button = (ButtonAdapter.ButtonView)renderer.RootView!;

    host.Surface.IsReadOnly = true;
    button.Activate();

    button.IsEnabled.Should().BeFalse();
    host.Sent.Should().BeEmpty();
  }

  /// <summary>Spec 016: a Modal still opens on a read-only surface, so its trigger button stays usable, but the button's event is not sent.</summary>
  [Fact]
  public async Task ReadOnly_ModalTriggerButton_StaysEnabledAndSendsNoEvent()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Modal", "trigger": "open", "content": "body"}, {"id": "open", "component": "Button", "child": "label", "action": {"event": {"name": "modalOpened"}}}, {"id": "label", "component": "Text", "text": "Details"}, {"id": "body", "component": "Text", "text": "More"}]"""));
    using var renderer = host.Render(SurfaceId);
    var modal = (ModalAdapter.ModalView)renderer.RootView!;

    host.Surface.IsReadOnly = true;
    var trigger = (ButtonAdapter.ButtonView)modal.Content;
    trigger.Activate();

    trigger.IsEnabled.Should().BeTrue();
    trigger.Opacity.Should().Be(1);
    host.Sent.Should().BeEmpty();
  }

  [Fact]
  public async Task ReadOnly_ButtonThatIsNoLongerTheModalTrigger_IsDisabledAgain()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Modal", "trigger": "open", "content": "body"}, {"id": "open", "component": "Button", "child": "label", "action": {"event": {"name": "modalOpened"}}}, {"id": "label", "component": "Text", "text": "Details"}, {"id": "body", "component": "Text", "text": "More"}]"""));
    using var renderer = host.Render(SurfaceId);
    var modal = (ModalAdapter.ModalView)renderer.RootView!;
    var oldTrigger = (ButtonAdapter.ButtonView)modal.Content;
    host.Surface.IsReadOnly = true;

    await host.ApplyAsync(Components("""[{"id": "root", "component": "Modal", "trigger": "summary", "content": "body"}, {"id": "summary", "component": "Text", "text": "Summary"}]"""));

    modal.Content.Should().NotBeSameAs(oldTrigger);
    oldTrigger.OpensModal.Should().BeFalse();
    oldTrigger.IsEnabled.Should().BeFalse();
  }

  [Fact]
  public async Task ReadOnly_ModalTriggerButtonWithAFailedCheck_StaysDisabled()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Modal", "trigger": "open", "content": "body"}, {"id": "open", "component": "Button", "child": "label", "action": {"event": {"name": "modalOpened"}}, "@checks": [{"condition": {"@call": "required", "args": {"value": {"@path": "/name"}}}}]}, {"id": "label", "component": "Text", "text": "Details"}, {"id": "body", "component": "Text", "text": "More"}]"""));
    using var renderer = host.Render(SurfaceId);
    var modal = (ModalAdapter.ModalView)renderer.RootView!;

    host.Surface.IsReadOnly = true;
    var trigger = (ButtonAdapter.ButtonView)modal.Content;

    trigger.OpensModal.Should().BeTrue();
    trigger.IsEnabled.Should().BeFalse();
  }

  [Fact]
  public async Task ReadOnly_ButtonWithAViewingFunction_StaysEnabledAndRuns()
  {
    var opener = new RecordingUrlOpener();
    await using var host = Host.Create(urlOpener: opener);
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Button", "child": "label", "action": {"functionCall": {"@call": "openUrl", "args": {"url": "https://example.com/source"}}}}, {"id": "label", "component": "Text", "text": "Open"}]"""));
    using var renderer = host.Render(SurfaceId);
    var button = (ButtonAdapter.ButtonView)renderer.RootView!;

    host.Surface.IsReadOnly = true;
    button.Activate();

    button.IsEnabled.Should().BeTrue();
    opener.Opened.Should().Equal(new Uri("https://example.com/source"));
  }

  [Fact]
  public async Task ReadOnly_ButtonWithAnAgentFunction_SendsNothing()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Button", "child": "label", "action": {"functionCall": {"@call": "bookRoom"}}}, {"id": "label", "component": "Text", "text": "Book"}]"""));
    using var renderer = host.Render(SurfaceId);
    var button = (ButtonAdapter.ButtonView)renderer.RootView!;

    host.Surface.IsReadOnly = true;
    button.Activate();

    button.IsEnabled.Should().BeFalse();
    host.Sent.Should().BeEmpty();
  }

  [Fact]
  public async Task ReadOnly_AgentDataUpdate_StillShows()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Column", "children": ["done", "name"]}, {"id": "done", "component": "CheckBox", "label": "Done", "value": {"@path": "/done"}}, {"id": "name", "component": "TextField", "value": {"@path": "/name"}}]"""));
    using var renderer = host.Render(SurfaceId);
    var commits = Commits(host.Surface);
    host.Surface.IsReadOnly = true;

    await host.ApplyAsync(Data("/", """{"done": true, "name": "Ada"}"""));

    ((CheckBoxAdapter.CheckBoxRow)renderer.RenderedViews["done"]).Box.IsChecked.Should().BeTrue();
    ((TextFieldAdapter.TextFieldView)renderer.RenderedViews["name"]).Input!.Text.Should().Be("Ada");
    commits.Should().BeEmpty();
  }

  [Fact]
  public async Task ReadOnlyChange_RendersEveryViewOfTheSurfaceAgain()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Column", "children": ["done", "go"]}, {"id": "done", "component": "CheckBox", "label": "Done", "value": {"@path": "/done"}}, {"id": "go", "component": "Button", "child": "label", "action": {"event": {"name": "go"}}}, {"id": "label", "component": "Text", "text": "Go"}]"""));
    using var first = host.Render(SurfaceId);
    using var second = host.Render(SurfaceId);
    SurfaceRenderer[] renderers = [first, second];

    host.Surface.IsReadOnly = true;
    var readOnlyViews = renderers.Select(renderer => (renderer.RenderedViews["done"].InputTransparent, renderer.RenderedViews["go"].IsEnabled)).ToArray();
    host.Surface.IsReadOnly = false;

    readOnlyViews.Should().Equal((true, false), (true, false));
    renderers.Should().OnlyContain(renderer => !renderer.RenderedViews["done"].InputTransparent && renderer.RenderedViews["go"].IsEnabled);
    SemanticProperties.GetHint(first.RenderedViews["done"]).Should().BeNull();
  }

  [Fact]
  public async Task ReadOnly_EditAfterUnlock_CommitsAgain()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "CheckBox", "label": "Done", "value": {"@path": "/done"}}]"""));
    using var renderer = host.Render(SurfaceId);
    var commits = Commits(host.Surface);
    var row = (CheckBoxAdapter.CheckBoxRow)renderer.RootView!;

    host.Surface.IsReadOnly = true;
    row.Box.IsChecked = true;
    host.Surface.IsReadOnly = false;
    row.Box.IsChecked = true;

    commits.Should().ContainSingle().Which.Value!.GetValue<bool>().Should().BeTrue();
  }

  [Fact]
  public async Task UnknownComponent_IsAPlaceholderAndOneError()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Column", "children": ["chart"]}, {"id": "chart", "component": "Chart"}]"""));
    using var renderer = host.Render(SurfaceId);

    await host.ApplyAsync(Components("""[{"id": "chart", "component": "Chart", "title": "Again"}]"""));

    renderer.RenderedViews["chart"].Should().BeOfType<Border>();
    host.Sent.Should().ContainSingle().Which.Error!.Code.Should().Be(A2UIErrorCodes.ValidationFailed);
  }

  [Fact]
  public async Task ComponentThatContainsItself_IsAPlaceholderAndOneError()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Column", "children": ["inner"]}, {"id": "inner", "component": "Card", "child": "root"}]"""));

    using var renderer = host.Render(SurfaceId);

    var card = (Border)renderer.RenderedViews["inner"];
    card.Content.Should().BeOfType<Border>().And.NotBeSameAs(renderer.RootView);
    host.Sent.Should().ContainSingle().Which.Error!.Code.Should().Be(A2UIErrorCodes.ValidationFailed);
  }

  [Fact]
  public async Task MovedChild_StaysLiveUnderItsNewParent()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Column", "children": ["left", "right"]}, {"id": "left", "component": "Column", "children": ["moved"]}, {"id": "right", "component": "Column", "children": []}, {"id": "moved", "component": "Text", "text": {"@path": "/title"}}]"""));
    await host.ApplyAsync(Data("/title", "\"Before\""));
    using var renderer = host.Render(SurfaceId);

    await host.ApplyAsync(Components("""[{"id": "left", "component": "Column", "children": []}, {"id": "right", "component": "Column", "children": ["moved"]}]"""));
    await host.ApplyAsync(Data("/title", "\"After\""));

    var right = ((FlexAdapter.FlexView)renderer.RenderedViews["right"]).Flex;
    TextOf((Label)right.Children.Should().ContainSingle().Subject).Should().Be("After");
    ((FlexAdapter.FlexView)renderer.RenderedViews["left"]).Flex.Children.Should().BeEmpty();
  }

  [Fact]
  public async Task SendFailure_KeepsTheSurfaceQueueRunning()
  {
    await using var host = Host.Create();
    var transport = new InProcessA2UITransport((_, _) => throw new IOException("The agent went away."));
    await transport.PostJsonAsync(Data("/x", "1"), CancellationToken.None);
    await transport.PostJsonAsync(CreateSurface, CancellationToken.None);
    await transport.PostJsonAsync(Data("/x", "2"), CancellationToken.None);
    transport.Complete();

    await host.Session.RunAsync(transport, CancellationToken.None);

    host.Surface.DataModel.Get("/x")!.GetValue<int>().Should().Be(2);
  }

  [Fact]
  public async Task AdapterThatFailsToCreate_IsCreatedAgainWhenItsComponentChanges()
  {
    await using var host = Host.Create(registry => registry.Register(A2UIConstants.BasicCatalogId, new FailOnceTextAdapter()));
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Column", "children": ["label"]}, {"id": "label", "component": "Text", "text": "First"}]"""));
    using var renderer = host.Render(SurfaceId);
    var failed = renderer.RenderedViews["label"];

    await host.ApplyAsync(Components("""[{"id": "label", "component": "Text", "text": "Second"}]"""));

    failed.Should().BeOfType<Border>();
    renderer.RenderedViews["label"].Should().BeOfType<Entry>().Which.Text.Should().Be("Second");
  }

  [Fact]
  public async Task AppAdapter_RegisteredLater_ReplacesTheBasicOne()
  {
    await using var host = Host.Create(registry => registry.Register(A2UIConstants.BasicCatalogId, new ShoutingTextAdapter()));
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Text", "text": "hello"}]"""));

    using var renderer = host.Render(SurfaceId);

    renderer.RootView.Should().BeOfType<Entry>().Which.Text.Should().Be("HELLO");
  }

  [Fact]
  public async Task Surfaces_ApplyInOrderOnTheirOwnQueues()
  {
    await using var host = Host.Create();
    var pending = new List<Task>
    {
      host.ApplyAsync(CreateSurface),
      host.ApplyAsync("""{"version": "1.0", "createSurface": {"surfaceId": "other"}}"""),
    };
    for (var index = 1; index <= 50; index++)
    {
      pending.Add(host.ApplyAsync(Data("/count", index.ToString(System.Globalization.CultureInfo.InvariantCulture))));
      pending.Add(host.ApplyAsync($$$"""{"version": "1.0", "updateDataModel": {"surfaceId": "other", "path": "/count", "value": {{{index * 2}}}}}"""));
    }

    await Task.WhenAll(pending);

    host.Surface.DataModel.Get("/count")!.GetValue<int>().Should().Be(50);
    host.Processor.Surfaces.TryGet("other", out var other).Should().BeTrue();
    other.DataModel.Get("/count")!.GetValue<int>().Should().Be(100);
    host.Sent.Should().BeEmpty();
  }

  private const string CreateSurface = """{"version": "1.0", "createSurface": {"surfaceId": "s"}}""";

  private static string Components(string componentsJson) =>
    $$$"""{"version": "1.0", "updateComponents": {"surfaceId": "s", "components": {{{componentsJson}}}}}""";

  private static string Data(string path, string valueJson) =>
    $$$"""{"version": "1.0", "updateDataModel": {"surfaceId": "s", "path": "{{{path}}}", "value": {{{valueJson}}}}}""";

  private static List<CodeSoupCafe.A2UI.Core.Surfaces.ValueCommittedEventArgs> Commits(CodeSoupCafe.A2UI.Core.Surfaces.Surface surface)
  {
    var commits = new List<CodeSoupCafe.A2UI.Core.Surfaces.ValueCommittedEventArgs>();
    surface.ValueCommitted += (_, commit) => commits.Add(commit);
    return commits;
  }

  private static string TextOf(Label label) => string.Concat(label.FormattedText?.Spans.Select(span => span.Text) ?? [label.Text]);

  private static IEnumerable<IVisualTreeElement> DescendantsOf(IVisualTreeElement element) =>
    element.GetVisualChildren().SelectMany(child => DescendantsOf(child).Prepend(child));

  private static JsonlReplayA2UITransport ReplayOf(IEnumerable<string> lines)
  {
    var bytes = Encoding.UTF8.GetBytes(string.Join('\n', lines));
    return new JsonlReplayA2UITransport(_ => Task.FromResult<Stream>(new MemoryStream(bytes)));
  }

  private sealed class ShoutingTextAdapter : ComponentAdapter<Entry>
  {
    public override string ComponentName => BasicComponent.Text;

    protected override Entry CreateView(ComponentContext context) => new();

    protected override void UpdateView(Entry view, ComponentContext context) => view.Text = context.String(BasicProperty.Text)?.ToUpperInvariant();
  }

  private sealed class FailOnceTextAdapter : ComponentAdapter<Entry>
  {
    private int createCount;

    public override string ComponentName => BasicComponent.Text;

    protected override Entry CreateView(ComponentContext context) =>
      ++createCount == 1 ? throw new InvalidOperationException("First create fails.") : new Entry();

    protected override void UpdateView(Entry view, ComponentContext context) => view.Text = context.String(BasicProperty.Text);
  }

  private sealed class ChartAdapter : ComponentAdapter<Label>
  {
    public override string ComponentName => "Chart";

    public override JsonObject Schema => (JsonObject)JsonNode.Parse("""{"type": "object", "properties": {"component": {"const": "Chart"}, "title": {"$ref": "common_types.json#/$defs/DynamicString"}}, "required": ["component"]}""")!;

    protected override Label CreateView(ComponentContext context) => new();

    protected override void UpdateView(Label view, ComponentContext context) => view.Text = context.String("title");
  }

  private sealed class RecordingUrlOpener : IUrlOpener
  {
    public List<Uri> Opened { get; } = [];

    public void Open(Uri url) => Opened.Add(url);
  }

  private sealed class ScriptedGate(bool allow) : IActionGate
  {
    public bool Allow { get; set; } = allow;

    public TaskCompletionSource Asked { get; private set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ActionRequest? LastRequest { get; private set; }

    public void Reset() => Asked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    public ValueTask<bool> AllowAsync(ActionRequest request, CancellationToken cancellationToken)
    {
      LastRequest = request;
      var allow = Allow;
      Asked.TrySetResult();
      return ValueTask.FromResult(allow);
    }
  }

  private sealed class RecordingDecorator(IComponentAdapter inner, string name, List<string> calls) : IComponentAdapter
  {
    public string ComponentName => inner.ComponentName;

    public JsonObject Schema => inner.Schema;

    public View Create(ComponentContext context)
    {
      calls.Add(name);
      return inner.Create(context);
    }

    public void Update(View view, ComponentContext context) => inner.Update(view, context);
  }

  private sealed class NoSchemaAdapter : ComponentAdapter<Label>
  {
    public override string ComponentName => "Gauge";

    protected override Label CreateView(ComponentContext context) => new();

    protected override void UpdateView(Label view, ComponentContext context)
    {
    }
  }

  private sealed class Host : IAsyncDisposable
  {
    private Host(Action<IComponentAdapterRegistry>? configure, IActionGate? actionGate, Action<string>? announce, IUrlOpener? urlOpener)
    {
      var registry = new ComponentAdapterRegistry(announce).AddBasicCatalog();
      configure?.Invoke(registry);
      Processor = new A2UIProcessor(FunctionRegistry.CreateBasic(urlOpener));
      Session = new A2UISession(Processor, registry, actionGate: actionGate);
      Session.MessageSent += (_, message) =>
      {
        lock (Sent)
        {
          Sent.Add(message);
        }
      };
    }

    public A2UIProcessor Processor { get; }

    public A2UISession Session { get; }

    public List<RendererToAgentEnvelope> Sent { get; } = [];

    public CodeSoupCafe.A2UI.Core.Surfaces.Surface Surface => Processor.Surfaces.TryGet(SurfaceId, out var surface) ? surface : throw new InvalidOperationException("No surface yet.");

    public static Host Create(Action<IComponentAdapterRegistry>? configure = null, IActionGate? actionGate = null, Action<string>? announce = null, IUrlOpener? urlOpener = null) =>
      new(configure, actionGate, announce, urlOpener);

    public Task ApplyAsync(string json) => Session.ApplyAsync(AgentToRendererEnvelope.Parse(json));

    // No dispatcher: each change flushes at once on the thread that made it.
    public SurfaceRenderer Render(string surfaceId) =>
      Processor.Surfaces.TryGet(surfaceId, out var surface)
        ? new SurfaceRenderer(Session, surface, null, NullLogger.Instance)
        : throw new InvalidOperationException($"No surface '{surfaceId}'.");

    public ValueTask DisposeAsync() => Session.DisposeAsync();
  }
}
