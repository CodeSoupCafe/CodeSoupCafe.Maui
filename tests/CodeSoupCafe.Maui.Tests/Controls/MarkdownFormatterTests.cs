using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class MarkdownFormatterTests
{
  private const double BaseSize = 14;

  private static FormattedString Format(string markdown, FontAttributes attributes = FontAttributes.None) =>
    MarkdownFormatter.Format(markdown, BaseSize, attributes);

  private static string TextOf(FormattedString formatted) => string.Concat(formatted.Spans.Select(span => span.Text));

  private static Span SpanWith(FormattedString formatted, string text) => formatted.Spans.Single(span => span.Text == text);

  [Fact]
  public void Heading_IsBold_AndSizedFromTheLabelFont()
  {
    var formatted = Format("## Key Points");

    TextOf(formatted).Should().Be("Key Points");
    var span = SpanWith(formatted, "Key Points");
    span.FontAttributes.Should().Be(FontAttributes.Bold);
    span.FontSize.Should().BeApproximately(BaseSize * 1.2, 0.001);
  }

  [Theory]
  [InlineData("# one", 1.35)]
  [InlineData("### three", 1.1)]
  [InlineData("#### four", 1.0)]
  [InlineData("###### six", 1.0)]
  public void Heading_ScalesByLevel(string markdown, double scale)
  {
    var formatted = Format(markdown);

    formatted.Spans.Last().FontSize.Should().BeApproximately(BaseSize * scale, 0.001);
  }

  [Theory]
  [InlineData("- first")]
  [InlineData("* first")]
  [InlineData("+ first")]
  public void Bullet_ForEveryMarker(string markdown)
  {
    TextOf(Format(markdown)).Should().Be("•  first");
  }

  [Theory]
  [InlineData("- top\n  - nested", "•  top\n  •  nested")]
  [InlineData("- top\n    - nested", "•  top\n    •  nested")]
  public void NestedBullet_KeepsItsText_AndIndentsFromTheSourceColumn(string markdown, string expected)
  {
    TextOf(Format(markdown)).Should().Be(expected);
  }

  [Fact]
  public void Numbered_KeepsTheSourceNumber()
  {
    TextOf(Format("3. third step")).Should().Be("3.  third step");
  }

  [Fact]
  public void Numbered_CountsEachItemFromTheSource()
  {
    TextOf(Format("1. one\n2. two")).Should().Be("1.  one\n2.  two");
  }

  [Fact]
  public void Bold_SplitsFromTheTextAroundIt()
  {
    var formatted = Format("say **loud** now");

    formatted.Spans.Select(span => (span.Text, span.FontAttributes)).Should().Equal(
      ("say ", FontAttributes.None),
      ("loud", FontAttributes.Bold),
      (" now", FontAttributes.None));
  }

  [Theory]
  [InlineData("*soft*")]
  [InlineData("_soft_")]
  public void Italic_ForBothMarkers(string markdown)
  {
    var formatted = Format(markdown);

    formatted.Spans.Should().ContainSingle();
    formatted.Spans[0].Text.Should().Be("soft");
    formatted.Spans[0].FontAttributes.Should().Be(FontAttributes.Italic);
  }

  [Fact]
  public void ItalicInsideBold_IsBoth()
  {
    var formatted = Format("**very *loud* here**");

    formatted.Spans.Select(span => (span.Text, span.FontAttributes)).Should().Equal(
      ("very ", FontAttributes.Bold),
      ("loud", FontAttributes.Bold | FontAttributes.Italic),
      (" here", FontAttributes.Bold));
  }

  [Fact]
  public void LabelBold_StaysOnEverySpan()
  {
    var formatted = Format("a *b* c", FontAttributes.Bold);

    formatted.Spans.Should().OnlyContain(span => span.FontAttributes.HasFlag(FontAttributes.Bold));
    SpanWith(formatted, "b").FontAttributes.Should().Be(FontAttributes.Bold | FontAttributes.Italic);
  }

  [Fact]
  public void InlineCode_HasTheCodeLook_WithoutBackticks()
  {
    var span = SpanWith(Format("run `dotnet build` first"), "dotnet build");

    span.FontFamily.Should().Be(MarkdownFormatter.CodeFontFamily);
    span.BackgroundColor.Should().Be(MarkdownFormatter.CodeBackgroundColor);
  }

  [Fact]
  public void Link_KeepsTheLinkText_AndDropsTheUrl()
  {
    TextOf(Format("see [the notes](https://example.com) today")).Should().Be("see the notes today");
  }

  [Fact]
  public void UnderscoresInsideAWord_StayPlainText()
  {
    var formatted = Format("field snake_case_name stays");

    formatted.Spans.Should().ContainSingle();
    formatted.Spans[0].Text.Should().Be("field snake_case_name stays");
    formatted.Spans[0].FontAttributes.Should().Be(FontAttributes.None);
  }

  [Fact]
  public void UnclosedMarker_StaysPlainText()
  {
    var formatted = Format("2 * 3 = 6");

    formatted.Spans.Should().ContainSingle();
    formatted.Spans[0].Text.Should().Be("2 * 3 = 6");
  }

  [Fact]
  public void FencedCode_DropsTheFences_AndHasTheCodeLook()
  {
    var formatted = Format("intro\n```json\n{ \"a\": 1 }\n```\nafter");

    TextOf(formatted).Should().Be("intro\n{ \"a\": 1 }\nafter");
    SpanWith(formatted, "{ \"a\": 1 }").FontFamily.Should().Be(MarkdownFormatter.CodeFontFamily);
  }

  [Fact]
  public void Rule_IsAGrayLine()
  {
    var formatted = Format("---");

    formatted.Spans.Should().ContainSingle();
    formatted.Spans[0].Text.Should().Be(MarkdownFormatter.RuleText);
    formatted.Spans[0].TextColor.Should().Be(Colors.Gray);
  }

  [Fact]
  public void TextOverADashLine_IsALevelTwoHeading()
  {
    var formatted = Format("Title\n---");

    TextOf(formatted).Should().Be("Title");
    SpanWith(formatted, "Title").FontSize.Should().BeApproximately(BaseSize * 1.2, 0.001);
  }

  [Fact]
  public void RuleAfterABlankLine_StaysARule()
  {
    TextOf(Format("Title\n\n---")).Should().Be("Title\n\n" + MarkdownFormatter.RuleText);
  }

  [Fact]
  public void Quote_HasAMarker_AndIsItalic()
  {
    var formatted = Format("> quoted line");

    TextOf(formatted).Should().Be(MarkdownFormatter.QuoteMarker + "quoted line");
    SpanWith(formatted, "quoted line").FontAttributes.Should().Be(FontAttributes.Italic);
  }

  [Fact]
  public void QuoteOnTwoLines_MarksEachLine()
  {
    TextOf(Format("> one\n> two")).Should().Be(MarkdownFormatter.QuoteMarker + "one\n" + MarkdownFormatter.QuoteMarker + "two");
  }

  [Fact]
  public void BlankLine_StaysBetweenParagraphs()
  {
    TextOf(Format("one\n\ntwo")).Should().Be("one\n\ntwo");
  }

  [Fact]
  public void LineBreak_InsideAParagraph_Stays()
  {
    TextOf(Format("one\ntwo")).Should().Be("one\ntwo");
  }

  [Theory]
  [InlineData("fish &amp; chips")]
  [InlineData("a <b>bold</b> word")]
  [InlineData("see <https://example.com> now")]
  public void EntitiesHtmlAndAutolinks_ShowAsWritten(string markdown)
  {
    TextOf(Format(markdown)).Should().Be(markdown);
  }

  [Fact]
  public void LinkReferenceDefinition_ShowsOnce_AsWritten()
  {
    TextOf(Format("para\n\n[foo]: http://x\n\nmore")).Should().Be("para\n\n[foo]: http://x\n\nmore");
  }

  [Theory]
  [InlineData("```\n```\nafter", "after")]
  [InlineData("intro\n```", "intro")]
  [InlineData("intro\n```\n```\nafter", "intro\nafter")]
  public void EmptyFence_ShowsNothing_AndDoesNotThrow(string markdown, string expected)
  {
    TextOf(Format(markdown)).Should().Be(expected);
  }

  [Theory]
  [InlineData(@"open C:\*.txt now")]
  [InlineData(@"see C:\docs\#1 and \[a\]")]
  public void Backslashes_ShowAsWritten(string markdown)
  {
    TextOf(Format(markdown)).Should().Be(markdown);
  }

  [Fact]
  public void BlankLineInsideAQuote_KeepsTheMarker()
  {
    var marker = MarkdownFormatter.QuoteMarker;

    TextOf(Format("> a\n>\n> b")).Should().Be(marker + "a\n" + marker + "\n" + marker + "b");
  }

  [Fact]
  public void BlankLineBetweenTwoQuotes_HasNoMarker()
  {
    var marker = MarkdownFormatter.QuoteMarker;

    TextOf(Format("> a\n\n> b")).Should().Be(marker + "a\n\n" + marker + "b");
  }

  [Fact]
  public void CarriageReturns_DoNotShow()
  {
    TextOf(Format("one\r\n\r\ntwo")).Should().Be("one\n\ntwo");
  }

  [Fact]
  public void EmptyInput_HasNoSpans()
  {
    Format(string.Empty).Spans.Should().BeEmpty();
  }

  [Fact]
  public void HasMarkers_IsFalse_ForPlainProse()
  {
    MarkdownFormatter.HasMarkers("The meeting ended at four.").Should().BeFalse();
  }

  [Fact]
  public void HasMarkers_IsTrue_ForMarkdown()
  {
    MarkdownFormatter.HasMarkers("**done**").Should().BeTrue();
  }

  [Fact]
  public void NoFontSize_UsesTheDefaultSize()
  {
    MarkdownFormatter.Format("**a**", 0, FontAttributes.None).Spans[0].FontSize.Should().Be(MarkdownFormatter.DefaultFontSize);
  }

  // Spec 369: a plain run is one span however many lines it has, so a long document makes few native spans.
  [Fact]
  public void PlainParagraphWithLineBreaks_IsOneSpan()
  {
    var formatted = Format("one\ntwo\nthree");

    formatted.Spans.Should().ContainSingle();
    formatted.Spans[0].Text.Should().Be("one\ntwo\nthree");
    formatted.Spans[0].FontAttributes.Should().Be(FontAttributes.None);
  }

  [Fact]
  public void PlainParagraphs_WithABlankLineBetween_AreOneSpan()
  {
    var formatted = Format("one\n\ntwo\n\nthree", FontAttributes.Bold);

    formatted.Spans.Should().ContainSingle();
    formatted.Spans[0].Text.Should().Be("one\n\ntwo\n\nthree");
    formatted.Spans[0].FontAttributes.Should().Be(FontAttributes.Bold);
  }

  [Fact]
  public void PlainListItems_AreOneSpan()
  {
    var formatted = Format("- a\n- b\n- c");

    formatted.Spans.Should().ContainSingle();
    formatted.Spans[0].Text.Should().Be("•  a\n•  b\n•  c");
  }

  [Fact]
  public void LineBreakInsideBold_KeepsTheBoldRuns_AndThePlainBreak()
  {
    var formatted = Format("**a\nb** c");

    formatted.Spans.Select(span => (span.Text, span.FontAttributes)).Should().Equal(
      ("a", FontAttributes.Bold),
      ("\n", FontAttributes.None),
      ("b", FontAttributes.Bold),
      (" c", FontAttributes.None));
  }

  [Fact]
  public void SplitBlocks_ReturnsEachTopLevelBlock_WithoutTheBlankLinesBetween()
  {
    var blocks = MarkdownFormatter.SplitBlocks("# Title\n\npara one\nline two\n\n- a\n- b\n\n> quote\n\n```\ncode\n```\n\n---\n\nlast");

    blocks.Should().Equal("# Title", "para one\nline two", "- a\n- b", "> quote", "```\ncode\n```", "---", "last");
  }

  [Fact]
  public void SplitBlocks_JoinedAndFormatted_ShowsTheSameTextAsTheWhole()
  {
    const string markdown = "# Title\n\npara **bold** one\n\n1. first\n2. second\n\nend";

    var joined = string.Join("\n\n", MarkdownFormatter.SplitBlocks(markdown).Select(block => TextOf(Format(block))));

    joined.Should().Be(TextOf(Format(markdown)));
  }

  [Theory]
  [InlineData("")]
  [InlineData("   \n\n")]
  public void SplitBlocks_Blank_IsEmpty(string markdown)
  {
    MarkdownFormatter.SplitBlocks(markdown).Should().BeEmpty();
  }

  [Theory]
  [InlineData("# Title\n\nsay **loud** now")]
  [InlineData("- a\n  - b\n\n> quote\n>\n> more\n\n---\n\n```\ncode\n```")]
  [InlineData("plain\ntext")]
  [InlineData("")]
  public void PlainText_IsTheJoinedSpanText(string markdown)
  {
    MarkdownFormatter.PlainText(markdown).Should().Be(TextOf(Format(markdown)));
  }

  [Fact]
  public void SplitBlocks_CarriageReturns_DoNotShow()
  {
    MarkdownFormatter.SplitBlocks("one\r\n\r\ntwo\r\nthree").Should().Equal("one", "two\nthree");
  }
}
