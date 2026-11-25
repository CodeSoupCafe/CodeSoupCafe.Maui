namespace AgentUI.Sample.Chat;

using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;

/// <summary>The colors of the mock chat, as free-friend's chat draws them.</summary>
internal static class ChatColors
{
  public static readonly Color UserBubbleLight = Color.FromArgb("#DCF8C6");
  public static readonly Color UserBubbleDark = Color.FromArgb("#005C4B");
  public static readonly Color AnswerBubbleLight = Color.FromArgb("#F0F0F0");
  public static readonly Color AnswerBubbleDark = Color.FromArgb("#2A2A2A");
  public static readonly Color StatusTextLight = Color.FromArgb("#666666");
  public static readonly Color StatusTextDark = Color.FromArgb("#AAAAAA");
  public static readonly Color DoneMarkLight = Color.FromArgb("#2E7D32");
  public static readonly Color DoneMarkDark = Color.FromArgb("#81C784");
  public static readonly Color SpinnerLight = Color.FromArgb("#007AFF");
  public static readonly Color SpinnerDark = Color.FromArgb("#0A84FF");
  public static readonly Color NoteLight = Color.FromArgb("#E8F4FD");
  public static readonly Color NoteDark = Color.FromArgb("#1A3A4A");
  public static readonly Color NoteTextLight = Color.FromArgb("#333333");
  public static readonly Color NoteTextDark = Color.FromArgb("#CCCCCC");
  public static readonly Color SendEnabled = Color.FromArgb("#007AFF");
  public static readonly Color SendDisabled = Color.FromArgb("#B0B0B0");
  public static readonly Color ComposerLight = Colors.White;
  public static readonly Color ComposerDark = Color.FromArgb("#1C1C1E");
  public static readonly Color ComposerStrokeLight = Color.FromArgb("#E0E0E0");
  public static readonly Color ComposerStrokeDark = Color.FromArgb("#3A3A3A");
}

/// <summary>A user message: a right-aligned green bubble. An edit made inside a surface shows the same way with a pencil.</summary>
public sealed class UserMessageView : ContentView
{
  private const double IconSize = 14;
  private const string EditIconName = "edit";

  public UserMessageView(string text, bool isSurfaceEdit = false)
  {
    var label = new Label { Text = text, FontSize = isSurfaceEdit ? 13 : 14, LineBreakMode = LineBreakMode.WordWrap, FontAttributes = isSurfaceEdit ? FontAttributes.Italic : FontAttributes.None };
    label.SetAppThemeColor(Label.TextColorProperty, Colors.Black, Colors.White);
    View content = label;
    if (isSurfaceEdit)
    {
      var icon = new SvgIcon { Source = IconSvg.FromMaterialName(EditIconName), IconSize = IconSize, VerticalOptions = LayoutOptions.Center };
      icon.SetAppThemeColor(SvgIcon.TintColorProperty, ChatColors.StatusTextLight, ChatColors.StatusTextDark);
      var row = new HorizontalStackLayout { Spacing = 6 };
      row.Add(icon);
      row.Add(label);
      content = row;
    }

    var bubble = new Border
    {
      StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12, 4, 12, 12) },
      Stroke = Colors.Transparent,
      Padding = new Thickness(12, 8),
      HorizontalOptions = LayoutOptions.End,
      Content = content,
    };
    bubble.SetAppThemeColor(VisualElement.BackgroundColorProperty, ChatColors.UserBubbleLight, ChatColors.UserBubbleDark);
    Content = new Grid { Padding = new Thickness(48, 4, 8, 4), Children = { bubble } };
  }
}

/// <summary>An answer: a left grey bubble with its status lines and streamed text, and the A2UI surface below the bubble.</summary>
public sealed class AssistantMessageView : ContentView
{
  private readonly VerticalStackLayout statusLines = new() { Spacing = 4, IsVisible = false };
  private readonly MarkdownLabel text = new() { FontSize = 14, LineBreakMode = LineBreakMode.WordWrap, IsVisible = false };
  private readonly Border bubble;
  private string markdown = string.Empty;
  private StatusLine? building;

  public AssistantMessageView()
  {
    text.SetAppThemeColor(Label.TextColorProperty, Colors.Black, Colors.White);
    var inside = new VerticalStackLayout { Spacing = 4 };
    inside.Add(statusLines);
    inside.Add(text);
    bubble = new Border
    {
      StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(4, 12, 12, 12) },
      Stroke = Colors.Transparent,
      Padding = new Thickness(12, 8),
      HorizontalOptions = LayoutOptions.Fill,
      IsVisible = false,
      Content = inside,
    };
    bubble.SetAppThemeColor(VisualElement.BackgroundColorProperty, ChatColors.AnswerBubbleLight, ChatColors.AnswerBubbleDark);
    var stack = new VerticalStackLayout { Spacing = 4 };
    stack.Add(bubble);
    stack.Add(SurfaceView);
    Content = new Grid { Padding = new Thickness(8, 4, 20, 4), Children = { stack } };
  }

  /// <summary>The answer's surface, below the bubble. Hidden until the answer has one.</summary>
  public A2UISurfaceView SurfaceView { get; } = new() { IsVisible = false };

  public void AppendText(string delta)
  {
    markdown += delta;
    text.MarkdownText = markdown;
    text.IsVisible = true;
    bubble.IsVisible = true;
  }

  public void AttachSurface(A2UISession session, string surfaceId)
  {
    SurfaceView.Session = session;
    SurfaceView.SurfaceId = surfaceId;
    SurfaceView.IsVisible = true;
  }

  /// <summary>A spinner line while the agent builds the surface.</summary>
  public void ShowBuilding(string statusText)
  {
    building ??= AddStatusLine(statusText, isDone: false);
  }

  /// <summary>Ends the building line with a check, when there is one.</summary>
  public void MarkPainted(string doneText)
  {
    building?.Complete(doneText);
    building = null;
  }

  /// <summary>A finished line with a check, such as an edit of an earlier answer.</summary>
  public void AddNote(string noteText) => AddStatusLine(noteText, isDone: true);

  private StatusLine AddStatusLine(string statusText, bool isDone)
  {
    var line = new StatusLine(statusText, isDone);
    statusLines.Add(line);
    statusLines.IsVisible = true;
    bubble.IsVisible = true;
    return line;
  }

  // One fixed sentence: a spinner while it runs, a check when it is done.
  private sealed class StatusLine : Grid
  {
    private const double SpinnerSize = 14;
    private const string DoneMark = "✓";

    private readonly LoadingOverlay spinner = new() { SpinnerSize = SpinnerSize, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    private readonly Label check = new() { Text = DoneMark, FontSize = 13, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center };
    private readonly Label sentence = new() { FontSize = 13, FontAttributes = FontAttributes.Italic, LineBreakMode = LineBreakMode.TailTruncation, VerticalOptions = LayoutOptions.Center };

    public StatusLine(string statusText, bool isDone)
    {
      ColumnDefinitions = [new ColumnDefinition(18), new ColumnDefinition(GridLength.Star)];
      ColumnSpacing = 6;
      spinner.SetAppThemeColor(LoadingOverlay.SpinnerColorProperty, ChatColors.SpinnerLight, ChatColors.SpinnerDark);
      check.SetAppThemeColor(Label.TextColorProperty, ChatColors.DoneMarkLight, ChatColors.DoneMarkDark);
      sentence.SetAppThemeColor(Label.TextColorProperty, ChatColors.StatusTextLight, ChatColors.StatusTextDark);
      sentence.Text = statusText;
      spinner.IsLoading = !isDone;
      check.IsVisible = isDone;
      this.Add(spinner, 0);
      this.Add(check, 0);
      this.Add(sentence, 1);
    }

    public void Complete(string doneText)
    {
      spinner.IsLoading = false;
      check.IsVisible = true;
      sentence.Text = doneText;
    }
  }
}

/// <summary>A note in the middle of the chat, such as a history reload or a declined call.</summary>
public sealed class ChatNoteView : ContentView
{
  public ChatNoteView(string text)
  {
    var label = new Label { Text = text, FontSize = 12, HorizontalTextAlignment = TextAlignment.Center };
    label.SetAppThemeColor(Label.TextColorProperty, ChatColors.NoteTextLight, ChatColors.NoteTextDark);
    var pill = new Border
    {
      StrokeShape = new RoundRectangle { CornerRadius = 10 },
      Stroke = Colors.Transparent,
      Padding = new Thickness(12, 6),
      HorizontalOptions = LayoutOptions.Center,
      Content = label,
    };
    pill.SetAppThemeColor(VisualElement.BackgroundColorProperty, ChatColors.NoteLight, ChatColors.NoteDark);
    Content = new Grid { Padding = new Thickness(24, 6), Children = { pill } };
  }
}
