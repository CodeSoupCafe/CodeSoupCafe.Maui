namespace AgentUI.Sample.WindowsUITests;

using System.Diagnostics;
using System.Globalization;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Capturing;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;

/// <summary>The built Windows sample, started on one chat scenario by its link. Each session is a new process, so no state carries between tests.</summary>
public sealed class SampleAppSession : IDisposable
{
  /// <summary>The folder that holds the build; the maui-build driver sets it. Default: the Debug build of the sample.</summary>
  public const string AppDirectoryVariable = "MAUI_TEST_APP_DIRECTORY";

  /// <summary>Where screenshots and videos go; the maui-build driver sets it. Default: ui-test next to this test assembly.</summary>
  public const string OutputDirectoryVariable = "MAUI_TEST_OUTPUT_DIRECTORY";

  /// <summary>1 records one video per scenario with ffmpeg.</summary>
  public const string RecordVariable = "MAUI_TEST_RECORD";

  /// <summary>The ffmpeg executable. Default: ffmpeg on the PATH.</summary>
  public const string FfmpegVariable = "MAUI_TEST_FFMPEG";

  public const string StatusAutomationId = "Chat.StatusLabel";
  public const string NextTurnAutomationId = "Chat.NextTurnButton";
  public const string ReloadAutomationId = "Chat.ReloadHistoryButton";
  public const string EditorAutomationId = "Chat.MessageEditor";

  private const string ExecutableName = "AgentUI.Sample.exe";
  private const string FfmpegName = "ffmpeg.exe";
  private const string RepositoryMarker = ".maui-build.conf";
  private const string DefaultBuildFolder = "samples/AgentUI.Sample/bin/Debug/net10.0-windows10.0.19041.0";
  private const string LinkFormat = "agentui-sample://chat/{0}";
  private const string RecordOn = "1";
  private const int VideoQuality = 26;
  private const int VideoFrameRate = 15;

  // Guards so a broken step fails the test with a screenshot instead of hanging it.
  private static readonly TimeSpan StartGuard = TimeSpan.FromSeconds(90);
  private static readonly TimeSpan StepGuard = TimeSpan.FromSeconds(30);
  private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(200);

  private readonly Application application;
  private readonly UIA3Automation automation = new();
  private readonly VideoRecorder? recorder;
  private readonly bool isRecording;
  private int shotNumber;

  private SampleAppSession(string scenarioId)
  {
    ScenarioId = scenarioId;
    var executable = FindExecutable();
    OutputDirectory = Path.Combine(Environment.GetEnvironmentVariable(OutputDirectoryVariable) is { Length: > 0 } output ? output : Path.Combine(AppContext.BaseDirectory, "ui-test"), scenarioId);
    Directory.CreateDirectory(OutputDirectory);
    var link = string.Format(CultureInfo.InvariantCulture, LinkFormat, scenarioId);
    application = Application.Launch(new ProcessStartInfo(executable, link) { WorkingDirectory = Path.GetDirectoryName(executable)! });
    Window = application.GetMainWindow(automation, StartGuard) ?? throw new InvalidOperationException($"{ExecutableName} showed no window.");
    if (Window.Patterns.Window.TryGetPattern(out var windowPattern))
    {
      windowPattern.SetWindowVisualState(WindowVisualState.Maximized);
    }

    Window.SetForeground();
    isRecording = Environment.GetEnvironmentVariable(RecordVariable) == RecordOn;
    if (isRecording)
    {
      recorder = new VideoRecorder(
        new VideoRecorderSettings { ffmpegPath = FindFfmpeg(), TargetVideoPath = Path.Combine(OutputDirectory, scenarioId + ".mp4"), VideoQuality = VideoQuality, FrameRate = VideoFrameRate },
        _ =>
        {
          var image = Capture.Screen();
          image.ApplyOverlays(new MouseOverlay(image));
          return image;
        });
    }
  }

  public string ScenarioId { get; }

  public Window Window { get; }

  public string OutputDirectory { get; }

  /// <summary>Starts the app on one scenario and runs the steps. A failed step saves FAILED.png first.</summary>
  public static void Play(string scenarioId, Action<SampleAppSession> steps)
  {
    using var session = new SampleAppSession(scenarioId);
    try
    {
      session.WaitForStatus($"{scenarioId} - ready");
      steps(session);
    }
    catch
    {
      session.Shot("FAILED");
      throw;
    }
  }

  /// <summary>Waits until the status line shows exactly this text.</summary>
  public void WaitForStatus(string text)
  {
    string? last = null;
    var found = Retry.WhileFalse(
      () =>
      {
        last = Window.FindFirstDescendant(condition => condition.ByAutomationId(StatusAutomationId))?.Name;
        return last == text;
      },
      StepGuard,
      PollInterval,
      throwOnTimeout: false,
      ignoreException: true);
    if (!found.Result)
    {
      throw new TimeoutException($"The status line never showed '{text}'. It shows '{last}'.");
    }
  }

  /// <summary>Waits until some element shows this text, on screen or scrolled away.</summary>
  public AutomationElement WaitForText(string text) =>
    Retry.WhileNull(() => FindText(text), StepGuard, PollInterval, throwOnTimeout: false, ignoreException: true).Result
    ?? throw new TimeoutException($"No element shows '{text}'.");

  /// <summary>Presses a page control by its AutomationId.</summary>
  public void TapId(string automationId) =>
    Press(Retry.WhileNull(() => Window.FindFirstDescendant(condition => condition.ByAutomationId(automationId)), StepGuard, PollInterval, throwOnTimeout: false, ignoreException: true).Result
      ?? throw new TimeoutException($"No element has AutomationId '{automationId}'."));

  /// <summary>Presses the element that shows this text, such as an A2UI button label or a dialog button.</summary>
  public void Tap(string text) => Press(WaitForText(text));

  /// <summary>Types into the first text field of the surfaces, then presses Enter so the field commits.</summary>
  public void TypeInFirstSurfaceField(string text)
  {
    var field = Retry.WhileNull(
      () => Window.FindAllDescendants(condition => condition.ByControlType(ControlType.Edit)).FirstOrDefault(edit => edit.AutomationId != EditorAutomationId),
      StepGuard,
      PollInterval,
      throwOnTimeout: false,
      ignoreException: true).Result ?? throw new TimeoutException("No text field shows in a surface.");
    Press(field);
    Keyboard.Type(text);
    Keyboard.Type(VirtualKeyShort.RETURN);
  }

  /// <summary>Scrolls the transcript until the element with this text is in view.</summary>
  public void ScrollTo(string text)
  {
    var element = WaitForText(text);
    if (element.Patterns.ScrollItem.TryGetPattern(out var scrollItem))
    {
      scrollItem.ScrollIntoView();
    }
  }

  public void PressEscape() => Keyboard.Type(VirtualKeyShort.ESCAPE);

  /// <summary>Saves the window as NN-name.png in the scenario folder.</summary>
  public void Shot(string name)
  {
    var file = Path.Combine(OutputDirectory, string.Create(CultureInfo.InvariantCulture, $"{++shotNumber:00}-{name}.png"));
    Capture.Element(Window).ToFile(file);
  }

  public void Dispose()
  {
    recorder?.Dispose();
    application.Close(killIfCloseFails: true);
    application.Dispose();
    automation.Dispose();
  }

  // Invoke for a native button; a mouse click for a tap gesture, such as an A2UI button or a check box caption.
  private void Press(AutomationElement element)
  {
    if (element.Patterns.ScrollItem.TryGetPattern(out var scrollItem))
    {
      scrollItem.ScrollIntoView();
    }

    if (element.Patterns.Invoke.TryGetPattern(out var invoke))
    {
      invoke.Invoke();
      return;
    }

    Window.SetForeground();
    element.Click(moveMouse: isRecording);
  }

  // An exact name first, then a name that contains the text, because a markdown label can carry more text.
  private AutomationElement? FindText(string text) =>
    Window.FindFirstDescendant(condition => condition.ByName(text))
    ?? Window.FindAllDescendants().FirstOrDefault(element => element.Properties.Name.ValueOrDefault?.Contains(text, StringComparison.Ordinal) == true);

  private static string FindExecutable()
  {
    var folder = Environment.GetEnvironmentVariable(AppDirectoryVariable) is { Length: > 0 } configured ? configured : Path.Combine(FindRepository(), DefaultBuildFolder);
    var executable = Directory.Exists(folder)
      ? Directory.EnumerateFiles(folder, ExecutableName, SearchOption.AllDirectories).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault()
      : null;
    return executable ?? throw new FileNotFoundException($"No {ExecutableName} under {folder}. Build it first: .\\scripts\\maui.ps1 build windows");
  }

  private static string FindRepository()
  {
    for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
    {
      if (File.Exists(Path.Combine(folder.FullName, RepositoryMarker)))
      {
        return folder.FullName;
      }
    }

    throw new DirectoryNotFoundException($"No {RepositoryMarker} above {AppContext.BaseDirectory}. Set {AppDirectoryVariable}.");
  }

  // A video needs ffmpeg; a missing one fails the test, so a run asked to record never passes without its video.
  private static string FindFfmpeg()
  {
    if (Environment.GetEnvironmentVariable(FfmpegVariable) is { Length: > 0 } configured)
    {
      return File.Exists(configured) ? configured : throw new FileNotFoundException($"{FfmpegVariable} names no file: {configured}");
    }

    var onPath = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
      .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
      .Select(folder => Path.Combine(folder, FfmpegName))
      .FirstOrDefault(File.Exists);
    return onPath ?? throw new FileNotFoundException($"Recording needs {FfmpegName} on the PATH, or set {FfmpegVariable}.");
  }
}
