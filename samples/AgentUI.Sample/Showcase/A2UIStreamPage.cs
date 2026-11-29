namespace AgentUI.Sample.Showcase;

using AgentUI.Sample.Resources.Strings;

/// <summary>A page around one A2UIDemo: what it shows, the buttons that play the agent, the surface, the sent messages, and the data model.</summary>
public abstract class A2UIStreamPage : ShowcasePage
{
  // Restore and Restart stay last; page tools go before them.
  private const int FixedToolCount = 2;

  private readonly FlexLayout tools;
  private bool hasStarted;

  protected A2UIStreamPage(string title, string description, A2UIDemo demo, bool showsDataModel)
    : base(title)
  {
    Demo = demo;
    tools = Wrap(
      Toggle(SampleStrings.ReadOnlySwitch, demo.IsReadOnly, isOn => demo.IsReadOnly = isOn),
      Action(SampleStrings.RestoreButton, () => _ = demo.RestoreAsync()),
      Action(SampleStrings.RestartButton, () => _ = StartAsync()));
    var sections = new List<View>
    {
      new Label { Text = description, FontSize = 13 },
      Section(SampleStrings.AgentToolsTitle, SampleStrings.AgentToolsDescription, tools),
      Section(SampleStrings.SurfaceTitle, SampleStrings.SurfaceDescription, demo.SurfaceView),
      Section(SampleStrings.CommitsHeader, SampleStrings.CommitsDescription, demo.Commits),
      Section(SampleStrings.MessagesHeader, SampleStrings.MessagesDescription, demo.Messages),
    };
    if (showsDataModel)
    {
      sections.Add(Section(SampleStrings.DataModelTitle, SampleStrings.DataModelDescription, demo.DataModel));
    }

    SetSections([.. sections]);
  }

  protected A2UIDemo Demo { get; }

  /// <summary>Adds a button that sends what an agent would send.</summary>
  protected void AddAgentTool(string text, Func<Task> run) => AddTool(Action(text, () => _ = run()));

  /// <summary>Adds a switch beside the agent buttons.</summary>
  protected void AddAgentToggle(string text, bool isOn, Action<bool> changed) => AddTool(Toggle(text, isOn, changed));

  /// <summary>Plays the stream from the start, then the page's own agent data.</summary>
  protected async Task StartAsync()
  {
    await Demo.StartAsync();
    await OnStartedAsync();
  }

  /// <summary>Runs after the stream played, for data the page sends as the agent.</summary>
  protected virtual Task OnStartedAsync() => Task.CompletedTask;

  // The stream plays once, when the page first shows; Restart plays it again.
  protected override async void OnAppearing()
  {
    base.OnAppearing();
    if (hasStarted)
    {
      return;
    }

    hasStarted = true;
    await StartAsync();
  }

  private void AddTool(View tool)
  {
    tool.Margin = new Thickness(0, 0, 8, 8);
    tools.Insert(tools.Count - FixedToolCount, tool);
  }
}
