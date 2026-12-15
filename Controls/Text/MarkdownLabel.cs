namespace CodeSoupCafe.Maui.Controls;

using Microsoft.Extensions.Logging;

/// <summary>A selectable Label that shows Markdown through <see cref="MarkdownFormatter"/>. Text with no marker shows at once; text with markers parses on the task pool, and the UI thread only makes the spans.</summary>
public class MarkdownLabel : SelectableLabel
{
  public static readonly BindableProperty MarkdownTextProperty = BindableProperty.Create(
    nameof(MarkdownText),
    typeof(string),
    typeof(MarkdownLabel),
    string.Empty,
    propertyChanged: OnMarkdownTextChanged);

  /// <summary>The Markdown source of the text the label shows now. Empty when it shows nothing.</summary>
  private string shownMarkdown = string.Empty;

  /// <summary>The newest text with markers that waits for the parser. Null when none waits.</summary>
  private string? waitingMarkdown;

  private bool isParsing;

  public string MarkdownText
  {
    get => (string)GetValue(MarkdownTextProperty);
    set => SetValue(MarkdownTextProperty, value);
  }

  /// <summary>Completes when the label shows the newest text. A caller that reads the spans awaits it.</summary>
  public Task Rendered { get; private set; } = Task.CompletedTask;

  // XAML can set the font after the text, and spans carry their own font, so a font change draws the spans again.
  protected override void OnPropertyChanged(string? propertyName = null)
  {
    base.OnPropertyChanged(propertyName);

    if ((propertyName == FontSizeProperty.PropertyName || propertyName == FontAttributesProperty.PropertyName)
      && (isParsing || FormattedText is not null))
    {
      Render(MarkdownText);
    }
  }

  private static void OnMarkdownTextChanged(BindableObject bindable, object oldValue, object newValue)
  {
    if (bindable is MarkdownLabel label && newValue is string markdownText)
    {
      label.Render(markdownText);
    }
  }

  private static ILogger<MarkdownLabel>? Logger => IPlatformApplication.Current?.Services?.GetService<ILogger<MarkdownLabel>>();

  private void Render(string markdownText)
  {
    if (string.IsNullOrWhiteSpace(markdownText))
    {
      waitingMarkdown = null;
      ShowPlain(string.Empty);
      return;
    }

    if (!MarkdownFormatter.HasMarkers(markdownText))
    {
      waitingMarkdown = null;
      ShowPlain(markdownText);
      return;
    }

    // A streaming text continues the shown one and keeps it until the spans are ready; any other text shows as written at once, so a reused row never shows another row's text.
    if (shownMarkdown.Length == 0 || !markdownText.StartsWith(shownMarkdown, StringComparison.Ordinal))
    {
      ShowPlain(markdownText);
    }

    waitingMarkdown = markdownText;
    if (!isParsing)
    {
      Rendered = ParseWaitingAsync();
    }
  }

  // One parse runs at a time. A text that comes during a parse replaces the one that waits, so only the newest text parses next.
  private async Task ParseWaitingAsync()
  {
    isParsing = true;
    try
    {
      while (waitingMarkdown is { } markdownText)
      {
        waitingMarkdown = null;
        var fontSize = FontSize;
        var fontAttributes = FontAttributes;
        try
        {
          var parsed = await Task.Run(() => MarkdownFormatter.Parse(markdownText, fontSize, fontAttributes));
          if (StillApplies(markdownText, fontSize, fontAttributes))
          {
            ShowStyled(markdownText, parsed);
          }
        }
        catch (Exception exception)
        {
          // The text must still show, so a parse failure shows it as written.
          Logger?.LogWarning(exception, "MarkdownLabel: the Markdown did not parse; the text shows as written");
          if (StillApplies(markdownText, fontSize, fontAttributes))
          {
            ShowPlain(markdownText);
          }
        }
      }
    }
    finally
    {
      isParsing = false;
    }
  }

  // A result shows when the label still has its text or a text that continues it, in the same font. A result for another text is dropped.
  private bool StillApplies(string markdownText, double fontSize, FontAttributes fontAttributes) =>
    MarkdownText.StartsWith(markdownText, StringComparison.Ordinal) && fontSize == FontSize && fontAttributes == FontAttributes;

  private void ShowStyled(string markdownText, MarkdownFormatter.ParsedText parsed)
  {
    var formatted = MarkdownFormatter.ToSpans(parsed);
    if (formatted.Spans is [var only] && IsPlain(only))
    {
      SetPlainText(only.Text);
    }
    else
    {
      FormattedText = formatted;
    }

    shownMarkdown = markdownText;
  }

  private void ShowPlain(string markdownText)
  {
    SetPlainText(markdownText);
    shownMarkdown = markdownText;
  }

  private bool IsPlain(Span span) =>
    span.FontAttributes == FontAttributes && span.FontFamily is null && span.BackgroundColor is null && span.TextColor is null
    && span.FontSize == (FontSize > 0 ? FontSize : MarkdownFormatter.DefaultFontSize);

  // Each Text change measures the native text again, so an equal value is not set.
  private void SetPlainText(string value)
  {
    if (FormattedText is not null)
    {
      FormattedText = null;
    }

    if (!string.Equals(Text, value, StringComparison.Ordinal))
    {
      Text = value;
    }
  }
}
