namespace AgentUI.Sample.Chat;

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;
using AGUI.Abstractions;
using CodeSoupCafe.A2UI.Core;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.A2UI.Core.Surfaces;
using CodeSoupCafe.Maui.AgentUI.Catalog;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.AgentUI.Transports;
using CodeSoupCafe.Maui.Controls;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Maui.Controls.Shapes;

/// <summary>A mock of free-friend's chat: plain MAUI bubbles and composer, one shared A2UI session, and a scripted AG-UI agent that plays one scenario file.</summary>
public sealed class ChatPage : ShowcasePage, IQueryAttributable
{
  private const string PickerAutomationId = "Chat.ScenarioPicker";
  private const string StatusAutomationId = "Chat.StatusLabel";
  private const string NextTurnAutomationId = "Chat.NextTurnButton";
  private const string ReloadAutomationId = "Chat.ReloadHistoryButton";
  private const string RestartAutomationId = "Chat.RestartButton";
  private const string EditorAutomationId = "Chat.MessageEditor";
  private const string SendAutomationId = "Chat.SendButton";
  private const string SendIconName = "send";
  private const string SurfaceIdKey = "surfaceId";
  private const string CreateSurfaceKey = "createSurface";
  private const string NullText = "null";
  private const double ComposerButtonSize = 40;
  private const double EditorMaximumHeight = 140;

  // The transcript follows new content while the view is this close to its end.
  private const double FollowSlack = 48;

  private readonly DialogActionGate gate = new() { FunctionCallsOnly = true };
  private readonly SemaphoreSlim startGate = new(1, 1);
  private readonly Picker picker = new() { Title = SampleStrings.ChatScenarioPickerTitle, AutomationId = PickerAutomationId };
  private readonly Label statusLabel = new() { FontSize = 13, FontAttributes = FontAttributes.Bold, AutomationId = StatusAutomationId };
  private readonly Label stepLabel = new() { FontSize = 12 };
  private readonly VerticalStackLayout transcript = new() { Padding = new Thickness(0, 8), Spacing = 2 };
  private readonly ScrollView transcriptScroll = new();
  private readonly Editor editor = new() { AutoSize = EditorAutoSizeOption.TextChanges, MaximumHeightRequest = EditorMaximumHeight, AutomationId = EditorAutomationId };
  private readonly SvgButton sendButton;
  private readonly Button nextTurnButton = new() { Text = SampleStrings.ChatNextTurnButton, AutomationId = NextTurnAutomationId };
  private readonly Button reloadButton = new() { Text = SampleStrings.ChatReloadHistoryButton, AutomationId = ReloadAutomationId };
  private readonly Button restartButton = new() { Text = SampleStrings.RestartButton, AutomationId = RestartAutomationId };
  private readonly List<ChatScenario> scenarios = [];
  private readonly Dictionary<string, AssistantMessageView> bubblesByMessageId = new(StringComparer.Ordinal);
  private readonly Dictionary<string, AssistantMessageView> bubblesBySurface = new(StringComparer.Ordinal);
  private readonly Dictionary<string, string> surfaceByActivity = new(StringComparer.Ordinal);
  private readonly List<string> surfaceOrder = [];
  private HashSet<string> readOnlySurfaceIds = new(StringComparer.Ordinal);
  private ChatScenario? scenario;
  private ChatScenarioAgent? agent;
  private A2UISession? session;
  private AGUIA2UITransport? transport;
  private AssistantMessageView? runBubble;
  private ILogger logger = NullLogger.Instance;
  private ILoggerFactory loggerFactory = NullLoggerFactory.Instance;
  private string? requestedScenarioId;
  private int chatGeneration;
  private int stepCount;
  private bool isBusy;
  private bool isReady;
  private bool isPickerSync;
  private bool runNotedEdit;
  private bool followEnd = true;

  public ChatPage()
    : base(SampleStrings.ChatPageTitle)
  {
    gate.Page = this;
    gate.Declined += (sender, request) => _ = AnswerDeclinedAsync(request);
    sendButton = new SvgButton
    {
      Source = IconSvg.FromMaterialName(SendIconName),
      Padding = 8,
      WidthRequest = ComposerButtonSize,
      HeightRequest = ComposerButtonSize,
      IconSize = 20,
      StrokeShape = new RoundRectangle { CornerRadius = 8 },
      BackgroundColor = ChatColors.SendDisabled,
      VerticalOptions = LayoutOptions.End,
      TintColor = Colors.White,
      AutomationId = SendAutomationId,
    };
    SemanticProperties.SetDescription(sendButton, SampleStrings.ChatSendButton);
    sendButton.Clicked += (_, _) => _ = SendTurnAsync(editor.Text);
    nextTurnButton.Clicked += (_, _) => _ = SendTurnAsync(null);
    reloadButton.Clicked += (_, _) => _ = ReloadHistoryAsync();
    restartButton.Clicked += (_, _) => _ = StartScenarioAsync(scenario?.Id ?? ChatScenario.BundledIds[0]);
    picker.SelectedIndexChanged += OnPickerChanged;
    transcriptScroll.Content = transcript;
    transcriptScroll.Scrolled += (_, e) => followEnd = e.ScrollY >= transcript.Height - transcriptScroll.Height - FollowSlack;
    transcript.SizeChanged += (_, _) => FollowEnd();
    SetBody(Layout());
  }

  public void ApplyQueryAttributes(IDictionary<string, object> query)
  {
    if (!query.TryGetValue(ChatLink.ScenarioQueryKey, out var value) || value is not string { Length: > 0 } scenarioId)
    {
      return;
    }

    requestedScenarioId = scenarioId;
    if (isReady)
    {
      _ = StartScenarioAsync(scenarioId);
    }
  }

  protected override async void OnAppearing()
  {
    base.OnAppearing();
    if (isReady || scenarios.Count > 0)
    {
      return;
    }

    var services = Handler?.MauiContext?.Services ?? IPlatformApplication.Current?.Services;
    loggerFactory = services?.GetService<ILoggerFactory>() ?? NullLoggerFactory.Instance;
    logger = loggerFactory.CreateLogger<ChatPage>();
    try
    {
      foreach (var id in ChatScenario.BundledIds)
      {
        scenarios.Add(await LoadScenarioAsync(id));
      }
    }
    catch (Exception exception)
    {
      logger.LogError(exception, "[Chat] A bundled scenario did not load");
      statusLabel.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.ChatFailedFormat, ChatScenario.BundledIds[scenarios.Count], exception.Message);
      return;
    }

    picker.ItemsSource = scenarios.Select(loaded => loaded.Title).ToList();

    // Ready before the first start, so a link that comes during it queues behind it on the start gate.
    isReady = true;
    await StartScenarioAsync(requestedScenarioId ?? ChatScenario.BundledIds[0]);
  }

  private static Task<ChatScenario> LoadScenarioAsync(string id) =>
    Task.Run(async () =>
    {
      await using var stream = await FileSystem.OpenAppPackageFileAsync(ChatScenario.FileName(id));
      return await ChatScenario.ParseAsync(stream, CancellationToken.None);
    });

  private View Layout()
  {
    var banner = new Border { Stroke = Colors.Transparent, Padding = new Thickness(12, 8) };
    banner.SetAppThemeColor(VisualElement.BackgroundColorProperty, ChatColors.NoteLight, ChatColors.NoteDark);
    var bannerStack = new VerticalStackLayout { Spacing = 2 };
    bannerStack.Add(picker);
    bannerStack.Add(statusLabel);
    bannerStack.Add(stepLabel);
    banner.Content = bannerStack;

    var tools = Wrap(nextTurnButton, reloadButton, restartButton);
    tools.Padding = new Thickness(8, 8, 8, 0);

    editor.SetAppThemeColor(Editor.TextColorProperty, Colors.Black, Colors.White);
    var composerRow = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 8 };
    composerRow.Add(editor, 0);
    composerRow.Add(sendButton, 1);
    var composer = new Border { StrokeShape = new RoundRectangle { CornerRadius = 0 }, Padding = 8, Content = composerRow };
    composer.SetAppThemeColor(VisualElement.BackgroundColorProperty, ChatColors.ComposerLight, ChatColors.ComposerDark);
    composer.SetAppTheme<Brush>(Border.StrokeProperty, new SolidColorBrush(ChatColors.ComposerStrokeLight), new SolidColorBrush(ChatColors.ComposerStrokeDark));

    var page = new Grid { RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto)] };
    page.Add(banner, 0, 0);
    page.Add(transcriptScroll, 0, 1);
    page.Add(tools, 0, 2);
    page.Add(composer, 0, 3);
    return page;
  }

  // A choice in the picker restarts the chat; a picker change the page made itself does not.
  private void OnPickerChanged(object? sender, EventArgs e)
  {
    if (!isPickerSync && picker.SelectedIndex >= 0 && picker.SelectedIndex < scenarios.Count)
    {
      _ = StartScenarioAsync(scenarios[picker.SelectedIndex].Id);
    }
  }

  // A new agent, session, and transcript for one scenario. An unknown id fails loudly in the status line.
  private async Task StartScenarioAsync(string scenarioId)
  {
    await startGate.WaitAsync();
    try
    {
      var loaded = scenarios.FirstOrDefault(candidate => candidate.Id == scenarioId) ?? await LoadScenarioAsync(scenarioId);
      var generation = ++chatGeneration;
      scenario = loaded;
      agent = new ChatScenarioAgent(loaded, (agentEvent, cancellationToken) => EmitAsync(agentEvent, generation, cancellationToken));
      transcript.Clear();
      bubblesByMessageId.Clear();
      bubblesBySurface.Clear();
      surfaceByActivity.Clear();
      surfaceOrder.Clear();
      readOnlySurfaceIds = new HashSet<string>(StringComparer.Ordinal);
      runBubble = null;
      stepCount = 0;
      isBusy = false;
      await StartSessionAsync();
      SyncPicker(loaded.Id);
      statusLabel.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.ChatStatusReadyFormat, loaded.Id);
      stepLabel.Text = loaded.Title;
    }
    catch (Exception exception)
    {
      logger.LogError(exception, "[Chat] Scenario {ScenarioId} did not start", scenarioId);
      statusLabel.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.ChatFailedFormat, scenarioId, exception.Message);
    }
    finally
    {
      UpdateComposer();
      startGate.Release();
    }
  }

  // A new session and transport over the same agent. The old transport ends, so its session stops reading.
  private async Task StartSessionAsync()
  {
    var oldSession = session;
    transport?.Complete();
    var functions = FunctionRegistry.CreateBasic(new LauncherUrlOpener(loggerFactory.CreateLogger<LauncherUrlOpener>()));
    var registry = new ComponentAdapterRegistry().AddBasicCatalog().UseCodeSoupCafeCatalog(functions);
    var created = new A2UISession(new A2UIProcessor(functions), registry, loggerFactory, gate);
    var generation = chatGeneration;
    created.Processor.Surfaces.SurfaceCreated += (_, surface) => OnSurfaceCreated(created, generation, surface);
    var createdTransport = new AGUIA2UITransport((forwardedProps, _) => StartRendererRun(forwardedProps, generation), loggerFactory.CreateLogger<AGUIA2UITransport>());
    session = created;
    transport = createdTransport;
    _ = created.RunAsync(createdTransport, CancellationToken.None);
    if (oldSession is not null)
    {
      await oldSession.DisposeAsync();
    }
  }

  // The page is the AG-UI client: each event goes to the transport first, then to the bubbles in order.
  private async ValueTask EmitAsync(BaseEvent agentEvent, int generation, CancellationToken cancellationToken)
  {
    if (generation != chatGeneration || transport is not { } current)
    {
      return;
    }

    await current.ReceiveAsync(agentEvent, cancellationToken);
    Dispatcher.Dispatch(() =>
    {
      if (generation == chatGeneration)
      {
        Show(agentEvent);
      }
    });
  }

  private void Show(BaseEvent agentEvent)
  {
    switch (agentEvent)
    {
      case RunStartedEvent:
        runBubble = null;
        runNotedEdit = false;
        break;
      case TextMessageStartEvent start:
        runBubble = AddAnswer();
        bubblesByMessageId[start.MessageId] = runBubble;
        break;
      case TextMessageContentEvent content when bubblesByMessageId.TryGetValue(content.MessageId, out var bubble):
        bubble.AppendText(content.Delta);
        break;
      case ActivitySnapshotEvent { ActivityType: AGUIA2UIBinding.SurfaceActivityType } snapshot:
        ShowSnapshot(snapshot);
        break;
    }
  }

  // A new activity with createSurface gets a surface in this run's bubble; any other activity edits the bubble that owns its surface.
  private void ShowSnapshot(ActivitySnapshotEvent snapshot)
  {
    var activityId = snapshot.MessageId;
    if (!snapshot.Content.TryGetProperty(AGUIA2UIBinding.OperationsKey, out var operations) || operations.ValueKind != JsonValueKind.Array)
    {
      if (!surfaceByActivity.ContainsKey(activityId))
      {
        EnsureRunBubble().ShowBuilding(SampleStrings.ChatBuildingText);
      }

      return;
    }

    if (surfaceByActivity.TryGetValue(activityId, out var knownSurfaceId))
    {
      NoteEdit(knownSurfaceId);
      return;
    }

    var (createdSurfaceId, targetSurfaceId) = SurfacesOf(operations);
    if (createdSurfaceId is { } surfaceId && !bubblesBySurface.ContainsKey(surfaceId) && session is { } current)
    {
      var bubble = EnsureRunBubble();
      bubble.AttachSurface(current, surfaceId);
      bubble.MarkPainted(SampleStrings.ChatBuiltText);
      bubblesBySurface[surfaceId] = bubble;
      surfaceOrder.Add(surfaceId);
      surfaceByActivity[activityId] = surfaceId;
      UpdateComposer();
    }
    else if ((createdSurfaceId ?? targetSurfaceId) is { } editedSurfaceId && bubblesBySurface.ContainsKey(editedSurfaceId))
    {
      surfaceByActivity[activityId] = editedSurfaceId;
      NoteEdit(editedSurfaceId);
    }
  }

  // An answer that edits a surface of an earlier answer says so in its own bubble.
  private void NoteEdit(string surfaceId)
  {
    var owner = bubblesBySurface[surfaceId];
    owner.MarkPainted(SampleStrings.ChatBuiltText);
    if (!runNotedEdit && !ReferenceEquals(owner, runBubble))
    {
      runNotedEdit = true;
      EnsureRunBubble().AddNote(SampleStrings.ChatEditedEarlierText);
    }
  }

  private static (string? Created, string? Target) SurfacesOf(JsonElement operations)
  {
    string? created = null;
    string? target = null;
    foreach (var operation in operations.EnumerateArray().Where(operation => operation.ValueKind == JsonValueKind.Object))
    {
      foreach (var message in operation.EnumerateObject().Where(property => property.Value.ValueKind == JsonValueKind.Object))
      {
        if (!message.Value.TryGetProperty(SurfaceIdKey, out var id) || id.ValueKind != JsonValueKind.String)
        {
          continue;
        }

        if (message.Name == CreateSurfaceKey)
        {
          created ??= id.GetString();
        }

        target ??= id.GetString();
      }
    }

    return (created, target);
  }

  private AssistantMessageView EnsureRunBubble() => runBubble ??= AddAnswer();

  private AssistantMessageView AddAnswer()
  {
    var bubble = new AssistantMessageView();
    AddToTranscript(bubble);
    return bubble;
  }

  private void AddToTranscript(View view)
  {
    followEnd = true;
    transcript.Add(view);
  }

  private void FollowEnd()
  {
    if (followEnd)
    {
      Dispatcher.Dispatch(async () => await transcriptScroll.ScrollToAsync(0, Math.Max(0, transcript.Height - transcriptScroll.Height), false));
    }
  }

  private async Task SendTurnAsync(string? typed)
  {
    if (isBusy || agent is not { NextUserText: { } scripted } current)
    {
      return;
    }

    isBusy = true;
    UpdateComposer();
    try
    {
      AddToTranscript(new UserMessageView(string.IsNullOrWhiteSpace(typed) ? scripted : typed.Trim()));
      editor.Text = string.Empty;
      if (await current.PlayNextTurnAsync(CancellationToken.None) is { } step)
      {
        FinishStep(current, step);
      }
    }
    catch (Exception exception)
    {
      Fail(current, exception);
    }
    finally
    {
      EndBusy(current);
    }
  }

  // The transport starts the run; it plays on its own, so a run started inside another run waits for it instead of blocking it.
  private Task StartRendererRun(JsonObject forwardedProps, int generation)
  {
    if (agent is { } current && generation == chatGeneration)
    {
      _ = PlayRendererRunAsync(current, forwardedProps);
    }

    return Task.CompletedTask;
  }

  private async Task PlayRendererRunAsync(ChatScenarioAgent current, JsonObject forwardedProps)
  {
    try
    {
      FinishStep(current, await current.RunAsync(forwardedProps, CancellationToken.None));
    }
    catch (Exception exception)
    {
      Dispatcher.Dispatch(() => Fail(current, exception));
    }
  }

  // The gate raised Declined on the main thread; the agent hears it in a new run.
  private async Task AnswerDeclinedAsync(ActionRequest request)
  {
    var call = request.Action.AgentCall;
    var name = call?.Name ?? request.Action.LocalCall?.Name;
    if (agent is not { } current || name is null)
    {
      return;
    }

    AddToTranscript(new ChatNoteView(string.Format(CultureInfo.CurrentCulture, SampleStrings.ChatDeclinedFormat, name)));
    try
    {
      FinishStep(current, await current.AnswerDeclinedAsync(name, call?.Arguments ?? request.Action.LocalCall?.Arguments, CancellationToken.None));
    }
    catch (Exception exception)
    {
      Fail(current, exception);
    }
  }

  // Saves each surface as snapshot text, starts a new session from those texts alone, and keeps only the last surface editable.
  private async Task ReloadHistoryAsync()
  {
    if (isBusy || agent is not { } current || session is not { } oldSession || surfaceOrder.Count == 0)
    {
      return;
    }

    isBusy = true;
    UpdateComposer();
    try
    {
      var saved = surfaceOrder
        .Select(surfaceId => oldSession.Processor.Surfaces.TryGet(surfaceId, out var surface) ? surface.ToSnapshot().ToJson() : null)
        .OfType<string>()
        .ToList();
      readOnlySurfaceIds = new HashSet<string>(surfaceOrder.Take(surfaceOrder.Count - 1), StringComparer.Ordinal);
      await current.RestoreHistoryAsync(CancellationToken.None);
      await StartSessionAsync();
      surfaceByActivity.Clear();
      var restored = session!;
      foreach (var bubble in bubblesBySurface.Values.Distinct())
      {
        bubble.SurfaceView.Session = restored;
      }

      foreach (var json in saved)
      {
        await restored.ApplyAsync(AgentToRendererEnvelope.Parse(json));
      }

      AddToTranscript(new ChatNoteView(string.Format(CultureInfo.CurrentCulture, SampleStrings.ChatReloadedFormat, saved.Count)));
      FinishStep(current, SampleStrings.ChatStepReloadedText);
    }
    catch (Exception exception)
    {
      Fail(current, exception);
    }
    finally
    {
      EndBusy(current);
    }
  }

  // The host sets read-only before the surface gets components, and shows each finished edit as a user bubble.
  private void OnSurfaceCreated(A2UISession owner, int generation, Surface surface)
  {
    surface.IsReadOnly = readOnlySurfaceIds.Contains(surface.SurfaceId);
    surface.ValueCommitted += (_, commit) => Dispatcher.Dispatch(() =>
    {
      if (generation == chatGeneration && ReferenceEquals(owner, session))
      {
        AddToTranscript(new UserMessageView(string.Format(CultureInfo.CurrentCulture, SampleStrings.ChatEditFormat, commit.Path, ValueText(commit.Value)), isSurfaceEdit: true));
      }
    });
  }

  private static string ValueText(JsonNode? value) =>
    value is JsonValue text && text.TryGetValue<string>(out var plain) ? plain : value?.ToJsonString() ?? NullText;

  private void FinishStep(ChatScenarioAgent current, ChatStep step)
  {
    var detail = step.TurnNumber is { } turn
      ? string.Format(CultureInfo.CurrentCulture, SampleStrings.ChatStepTurnFormat, turn, current.TurnCount)
      : string.Format(CultureInfo.CurrentCulture, SampleStrings.ChatStepAnswerFormat, step.AnswerKey);
    FinishStep(current, detail);
  }

  // Posted after the bubbles of the run, so a flow that waits for the done marker sees them.
  private void FinishStep(ChatScenarioAgent current, string detail) => Dispatcher.Dispatch(() =>
  {
    if (!ReferenceEquals(current, agent) || scenario is not { } shown)
    {
      return;
    }

    stepCount++;
    statusLabel.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.ChatStatusDoneFormat, shown.Id, stepCount);
    stepLabel.Text = detail;
    UpdateComposer();
  });

  // A run of a chat that a Restart replaced is logged only; it never touches the chat on screen.
  private void Fail(ChatScenarioAgent current, Exception exception)
  {
    if (!ReferenceEquals(current, agent))
    {
      logger.LogWarning(exception, "[Chat] A run of a replaced chat failed");
      return;
    }

    logger.LogError(exception, "[Chat] A chat step failed in scenario {ScenarioId}", scenario?.Id);
    statusLabel.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.ChatFailedFormat, scenario?.Id, exception.Message);
  }

  private void EndBusy(ChatScenarioAgent current)
  {
    if (ReferenceEquals(current, agent))
    {
      isBusy = false;
      UpdateComposer();
    }
  }

  private void UpdateComposer()
  {
    var next = agent?.NextUserText;
    var canSend = next is not null && !isBusy;
    nextTurnButton.IsEnabled = canSend;
    sendButton.IsEnabled = canSend;
    sendButton.BackgroundColor = canSend ? ChatColors.SendEnabled : ChatColors.SendDisabled;
    editor.Placeholder = next ?? SampleStrings.ChatNoMoreTurns;
    reloadButton.IsEnabled = !isBusy && surfaceOrder.Count > 0;
  }

  private void SyncPicker(string scenarioId)
  {
    isPickerSync = true;
    picker.SelectedIndex = scenarios.FindIndex(candidate => candidate.Id == scenarioId);
    isPickerSync = false;
  }
}
