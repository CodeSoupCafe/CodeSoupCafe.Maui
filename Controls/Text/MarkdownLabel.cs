namespace CodeSoupCafe.Maui.Controls;

using Microsoft.Extensions.Logging;

/// <summary>A selectable Label that shows Markdown through <see cref="MarkdownFormatter"/>. Streaming sets the text many times per answer, so text with no marker skips the parser.</summary>
public class MarkdownLabel : SelectableLabel
{
  public static readonly BindableProperty MarkdownTextProperty = BindableProperty.Create(
    nameof(MarkdownText),
    typeof(string),
    typeof(MarkdownLabel),
    string.Empty,
    propertyChanged: OnMarkdownTextChanged);

  public string MarkdownText
  {
    get => (string)GetValue(MarkdownTextProperty);
    set => SetValue(MarkdownTextProperty, value);
  }

  // XAML can set the font after the text, and spans carry their own font, so a font change draws the spans again.
  protected override void OnPropertyChanged(string? propertyName = null)
  {
    base.OnPropertyChanged(propertyName);

    if ((propertyName == FontSizeProperty.PropertyName || propertyName == FontAttributesProperty.PropertyName)
      && FormattedText is not null)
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
      SetPlainText(string.Empty);
      return;
    }

    if (!MarkdownFormatter.HasMarkers(markdownText))
    {
      SetPlainText(markdownText);
      return;
    }

    try
    {
      var formatted = MarkdownFormatter.Format(markdownText, FontSize, FontAttributes);
      if (formatted.Spans is [var only] && IsPlain(only))
      {
        SetPlainText(only.Text);
        return;
      }

      FormattedText = formatted;
    }
    catch (Exception exception)
    {
      // The text must still show, so a parse failure shows it as written.
      Logger?.LogWarning(exception, "MarkdownLabel: the Markdown did not parse; the text shows as written");
      SetPlainText(markdownText);
    }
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
