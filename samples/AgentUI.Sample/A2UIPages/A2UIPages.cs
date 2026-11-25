namespace AgentUI.Sample.A2UIPages;

using System.Globalization;
using System.Text.Json.Nodes;
using AgentUI.Sample.Library;
using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.AgentUI.Hosting;

/// <summary>All 18 basic components on stock MAUI controls, in three tabs.</summary>
public sealed class BasicCatalogPage() : A2UIStreamPage(
  SampleStrings.BasicCatalogPageTitle,
  SampleStrings.BasicCatalogPageDescription,
  new A2UIDemo("basic", "a2ui/basic_catalog.jsonl"),
  showsDataModel: true);

/// <summary>The 14 basic functions, and @checks on fields and buttons.</summary>
public sealed class FunctionsPage : A2UIStreamPage
{
  public FunctionsPage()
    : base(SampleStrings.FunctionsPageTitle, SampleStrings.FunctionsPageDescription, new A2UIDemo("functions", "a2ui/functions.jsonl"), showsDataModel: true)
  {
    AddAgentTool(SampleStrings.FillValidFormButton, FillValidFormAsync);
  }

  private async Task FillValidFormAsync()
  {
    await Demo.PostAsync(Demo.UpdateDataModel("/email", "ada@example.com"));
    await Demo.PostAsync(Demo.UpdateDataModel("/code", "ABC-123"));
    await Demo.PostAsync(Demo.UpdateDataModel("/quantity", "4"));
  }
}

/// <summary>Two-way bindings, a ChildList template with relative paths and @index, and agent data patches.</summary>
public sealed class BindingPage : A2UIStreamPage
{
  private static readonly string[] Names = ["Dev", "Eli", "Fay", "Gus", "Hana", "Ivo"];

  public BindingPage()
    : base(SampleStrings.BindingPageTitle, SampleStrings.BindingPageDescription, new A2UIDemo("binding", "a2ui/binding.jsonl"), showsDataModel: true)
  {
    AddAgentTool(SampleStrings.AddPersonButton, AddPersonAsync);
    AddAgentTool(SampleStrings.RemovePersonButton, RemovePersonAsync);
    AddAgentTool(SampleStrings.RenameTitleButton, () => Demo.PostAsync(Demo.UpdateDataModel("/title", string.Format(CultureInfo.CurrentCulture, SampleStrings.RenamedTitleFormat, DateTime.Now))));
  }

  // "-" appends to the array, as JSON Pointer allows.
  private Task AddPersonAsync()
  {
    var count = (Demo.DataModelSnapshot?["people"] as JsonArray)?.Count ?? 0;
    return Demo.PostAsync(Demo.UpdateDataModel("/people/-", new JsonObject { ["name"] = Names[count % Names.Length], ["role"] = SampleStrings.NewRole }));
  }

  private Task RemovePersonAsync()
  {
    if (Demo.DataModelSnapshot?["people"] is not JsonArray { Count: > 0 } people)
    {
      return Task.CompletedTask;
    }

    people.RemoveAt(people.Count - 1);
    return Demo.PostAsync(Demo.UpdateDataModel("/people", people));
  }
}

/// <summary>Event actions, an agent function the page answers, a local function, the action gate, and sendDataModel.</summary>
public sealed class ActionsPage : A2UIStreamPage
{
  private readonly DialogActionGate gate;

  public ActionsPage()
    : this(new DialogActionGate())
  {
  }

  private ActionsPage(DialogActionGate gate)
    : base(SampleStrings.ActionsPageTitle, SampleStrings.ActionsPageDescription, new A2UIDemo("actions", "a2ui/actions.jsonl", AnswerAsync, gate), showsDataModel: true)
  {
    this.gate = gate;
    gate.Page = this;
    AddAgentToggle(SampleStrings.GateToggle, true, isOn => this.gate.IsEnabled = isOn);
  }

  // The scripted agent: a weather answer for the agent function, and a receipt for each event.
  private static async Task AnswerAsync(RendererToAgentEnvelope message, A2UIDemo demo)
  {
    if (message.CallAgentFunction is { } call)
    {
      var city = call.CallFunction.Args?["city"]?.ToString() ?? string.Empty;
      var answer = string.Format(CultureInfo.CurrentCulture, SampleStrings.WeatherAnswerFormat, city);
      await demo.PostAsync(new JsonObject
      {
        ["version"] = A2UIConstants.ProtocolVersion,
        ["agentFunctionResponse"] = new JsonObject { ["functionCallId"] = call.FunctionCallId, ["value"] = answer },
      });
      await demo.PostAsync(demo.UpdateDataModel("/lastAnswer", answer));
    }
    else if (message.Action is { } action)
    {
      await demo.PostAsync(demo.UpdateDataModel("/lastAnswer", string.Format(CultureInfo.CurrentCulture, SampleStrings.ActionReceivedFormat, action.Name, action.Context.ToJsonString())));
    }
  }

  /// <summary>Asks the user before each action runs or goes to the agent, on the main thread.</summary>
  private sealed class DialogActionGate : IActionGate
  {
    public bool IsEnabled { get; set; } = true;

    public Page? Page { get; set; }

    public async ValueTask<bool> AllowAsync(ActionRequest request, CancellationToken cancellationToken)
    {
      if (!IsEnabled || Page is not { } page)
      {
        return true;
      }

      var prepared = request.Action;
      var what = prepared.Message?.Action?.Name ?? prepared.LocalCall?.Name ?? prepared.AgentCall?.Name ?? string.Empty;
      var details = prepared.Message?.Action?.Context.ToJsonString() ?? prepared.LocalCall?.Arguments.ToJsonString() ?? prepared.AgentCall?.Arguments.ToJsonString() ?? string.Empty;
      var text = string.Format(CultureInfo.CurrentCulture, SampleStrings.GateMessageFormat, what, details);
      return await MainThread.InvokeOnMainThreadAsync(() => page.DisplayAlertAsync(SampleStrings.GateTitle, text, SampleStrings.AllowText, SampleStrings.DeclineText));
    }
  }
}

/// <summary>@accessibility: labels, a bound description, a live region, and a bound hidden flag.</summary>
public sealed class AccessibilityPage() : A2UIStreamPage(
  SampleStrings.AccessibilityPageTitle,
  SampleStrings.AccessibilityPageDescription,
  new A2UIDemo("accessibility", "a2ui/accessibility.jsonl", CountAsync),
  showsDataModel: true)
{
  // The scripted agent adds one on each addOne action, so the live region announces the new value.
  private static Task CountAsync(RendererToAgentEnvelope message, A2UIDemo demo)
  {
    if (message.Action is not { Name: "addOne" })
    {
      return Task.CompletedTask;
    }

    var count = demo.DataModelSnapshot?["count"]?.GetValue<double>() ?? 0;
    return demo.PostAsync(demo.UpdateDataModel("/count", count + 1));
  }
}

/// <summary>The CodeSoupCafe catalog: Icon on SvgIcon, Tabs on CardToggleView, ToggleTabs with the user's fit, and VectorCanvas with agent zoom calls.</summary>
public sealed class LibraryCatalogPage : A2UIStreamPage
{
  private const string PlanComponentId = "plan";
  private const string ZoomCallIdFormat = "zoom_{0}";
  private const string CommonPath = "common";
  private const string ProgressKey = "progress";
  private const string BusyKey = "busy";
  private const double ProgressStep = 0.25;

  private readonly TitleFitPreference preference;
  private int callNumber;

  public LibraryCatalogPage()
    : this(new TitleFitPreference())
  {
  }

  private LibraryCatalogPage(TitleFitPreference preference)
    : base(SampleStrings.LibraryCatalogPageTitle, SampleStrings.LibraryCatalogPageDescription,
      new A2UIDemo("library", "a2ui/library_catalog.jsonl", catalogOptions: new CodeSoupCafeCatalogOptions { TitleFit = () => preference.Fit }), showsDataModel: true)
  {
    this.preference = preference;
    AddAgentTool(SampleStrings.AgentZoomToFitButton, () => CallAsync("zoomToFit", []));
    AddAgentTool(SampleStrings.AgentZoomToKitchenButton, () => CallAsync("zoomToElement", new JsonObject { [LibraryProperty.ElementId] = "kitchen" }));
    AddAgentTool(SampleStrings.AgentSelectBedroomButton, () => Demo.PostAsync(Demo.UpdateDataModel("/canvas/selection", "bedroom")));
    AddAgentTool(SampleStrings.AgentMonthViewButton, () => Demo.PostAsync(Demo.UpdateDataModel("/calendar/view", "month")));
    AddAgentTool(SampleStrings.AgentWeekViewButton, () => Demo.PostAsync(Demo.UpdateDataModel("/calendar/view", "week")));
    AddAgentTool(SampleStrings.AgentDayViewButton, () => Demo.PostAsync(Demo.UpdateDataModel("/calendar/view", "day")));
    AddAgentTool(SampleStrings.AgentAdvanceProgressButton, AdvanceProgressAsync);
    AddAgentTool(SampleStrings.AgentToggleLoadingButton, ToggleLoadingAsync);
    AddAgentToggle(SampleStrings.ShrinkTitlesToggle, true, isOn =>
    {
      this.preference.Fit = isOn ? ToggleTitleFit.Shrink : ToggleTitleFit.Scroll;
      _ = StartAsync();
    });
  }

  // The agent sends the floor plan and the calendar events as data, so the stream stays small and the events sit around today.
  protected override async Task OnStartedAsync()
  {
    await Demo.PostAsync(Demo.UpdateDataModel("/canvas/svg", VectorCanvasPage.FloorPlanSvg));
    await Demo.PostAsync(Demo.UpdateDataModel("/calendar/events", SampleCalendar.EventsJson()));
    await Demo.PostAsync(Demo.UpdateDataModel("/calendar/selected", DateTime.Today.ToString(CalendarAdapter.DateFormat, CultureInfo.InvariantCulture)));
  }

  // The agent moves the bar a quarter at a time and wraps to zero, so the bar is never stuck at full.
  private Task AdvanceProgressAsync()
  {
    var current = Demo.DataModelSnapshot?[CommonPath]?[ProgressKey]?.GetValue<double>() ?? 0;
    var next = current >= 1 ? 0 : current + ProgressStep;
    return Demo.PostAsync(Demo.UpdateDataModel($"/{CommonPath}/{ProgressKey}", next));
  }

  private Task ToggleLoadingAsync()
  {
    var busy = Demo.DataModelSnapshot?[CommonPath]?[BusyKey]?.GetValue<bool>() ?? false;
    return Demo.PostAsync(Demo.UpdateDataModel($"/{CommonPath}/{BusyKey}", !busy));
  }

  private Task CallAsync(string name, JsonObject arguments)
  {
    arguments[LibraryProperty.SurfaceId] = Demo.SurfaceId;
    arguments[LibraryProperty.ComponentId] = PlanComponentId;
    var id = string.Format(CultureInfo.InvariantCulture, ZoomCallIdFormat, ++callNumber);
    return Demo.PostAsync(A2UIDemo.CallRendererFunction(id, name, CodeSoupCafeCatalog.CatalogId, arguments));
  }

  /// <summary>The user's title fit preference, read each time a ToggleTabs renders.</summary>
  private sealed class TitleFitPreference
  {
    public ToggleTitleFit Fit { get; set; } = ToggleTitleFit.Shrink;
  }
}
