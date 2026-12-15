using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

/// <summary>Text with markers parses off the calling thread; the label shows the text as written until the spans are ready.</summary>
public class MarkdownLabelTests
{
  public MarkdownLabelTests() => InlineDispatcher.Install();

  private static string SpanTextOf(Label label) => string.Concat(label.FormattedText!.Spans.Select(span => span.Text));

  [Fact]
  public void PlainText_ShowsAtOnce_WithNoSpans()
  {
    var label = new MarkdownLabel { MarkdownText = "Saved at four" };

    label.Text.Should().Be("Saved at four");
    label.FormattedText.Should().BeNull();
    label.Rendered.IsCompleted.Should().BeTrue();
  }

  [Fact]
  public async Task TextWithMarkers_ShowsAsSpans_WhenRenderedCompletes()
  {
    var label = new MarkdownLabel { MarkdownText = "pick **this** up" };

    await label.Rendered;

    SpanTextOf(label).Should().Be("pick this up");
    label.FormattedText!.Spans.Single(span => span.Text == "this").FontAttributes.Should().Be(FontAttributes.Bold);
  }

  [Fact]
  public async Task NewerText_ReplacesTheTextThatWaits()
  {
    var label = new MarkdownLabel { MarkdownText = "**first**" };
    label.MarkdownText = "**second** answer";

    await label.Rendered;

    SpanTextOf(label).Should().Be("second answer");
  }

  [Fact]
  public async Task PlainText_AfterTextWithMarkers_WinsOverTheParseInFlight()
  {
    var label = new MarkdownLabel { MarkdownText = "**bold** start" };
    label.MarkdownText = "plain now";

    await label.Rendered;

    label.FormattedText.Should().BeNull();
    label.Text.Should().Be("plain now");
  }

  [Fact]
  public async Task FontSizeSetAfterTheText_DrawsTheSpansInTheNewSize()
  {
    var label = new MarkdownLabel { MarkdownText = "## Key Points\nbody" };
    label.FontSize = 20;

    await label.Rendered;

    var body = label.FormattedText!.Spans.Last();
    body.Text.Should().EndWith("body");
    body.FontSize.Should().Be(20);
  }

  [Fact]
  public void Parse_ThenToSpans_GivesTheSameSpansAsFormat()
  {
    const string Markdown = "## Title\n- one\n- **two**";

    var twoSteps = MarkdownFormatter.ToSpans(MarkdownFormatter.Parse(Markdown, 14, FontAttributes.None));
    var oneStep = MarkdownFormatter.Format(Markdown, 14, FontAttributes.None);

    twoSteps.Spans.Select(span => (span.Text, span.FontSize, span.FontAttributes))
      .Should().Equal(oneStep.Spans.Select(span => (span.Text, span.FontSize, span.FontAttributes)));
  }
}
