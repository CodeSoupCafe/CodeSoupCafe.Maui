namespace CodeSoupCafe.Maui.Controls;

using System.Globalization;
using System.Text;
using Markdig;
using Markdig.Parsers;
using Markdig.Parsers.Inlines;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

/// <summary>Turns Markdown into label spans. Markdig parses; this maps headings, lists, quotes, rules, code, and emphasis. Text it does not style shows as written.</summary>
public static class MarkdownFormatter
{
  public const double DefaultFontSize = 14;
  public const string CodeFontFamily = "Courier";
  public const string RuleText = "──────────";
  public const string QuoteMarker = "▎  ";

  private const string BulletMarker = "•  ";
  private const string NumberSuffix = ".  ";
  private const char LineFeed = '\n';

  /// <summary>Low-alpha gray, so inline code reads the same in the light and dark theme.</summary>
  public static readonly Color CodeBackgroundColor = Color.FromArgb("#20808080");

  private static readonly char[] MarkerCharacters = ['#', '*', '_', '`', '[', '>', '-'];

  private static readonly MarkdownPipeline Pipeline = CreatePipeline();

  /// <summary>False when the text holds no character a styled form needs. Streaming text calls this on every update, so plain text skips the parser.</summary>
  public static bool HasMarkers(string text) => text.IndexOfAny(MarkerCharacters) >= 0;

  /// <summary>Spans for the label. The label font size and attributes are the base of every span.</summary>
  public static FormattedString Format(string markdown, double fontSize, FontAttributes fontAttributes) =>
    ToSpans(Parse(markdown, fontSize, fontAttributes));

  /// <summary>The parse half of <see cref="Format"/>: the styled runs as plain data. It makes no span, so any thread may call it.</summary>
  public static ParsedText Parse(string markdown, double fontSize, FontAttributes fontAttributes)
  {
    var baseFontSize = fontSize > 0 ? fontSize : DefaultFontSize;
    return new ParsedText(Write(markdown, baseFontSize, fontAttributes), baseFontSize);
  }

  /// <summary>The span half of <see cref="Format"/>. Spans are UI objects, so the UI thread calls it.</summary>
  public static FormattedString ToSpans(ParsedText parsed)
  {
    ArgumentNullException.ThrowIfNull(parsed);
    var baseFontSize = parsed.BaseFontSize;
    var formatted = new FormattedString();
    foreach (var run in parsed.Runs)
    {
      var span = new Span { Text = run.Text.ToString(), FontSize = run.Style?.FontSize ?? baseFontSize, FontAttributes = run.Style?.Attributes ?? FontAttributes.None, TextColor = run.TextColor };
      if (run.Style is { IsCode: true })
      {
        span.FontFamily = CodeFontFamily;
        span.BackgroundColor = CodeBackgroundColor;
      }

      formatted.Spans.Add(span);
    }

    return formatted;
  }

  /// <summary>The text the label shows, without Markdown marks: the same text as <see cref="Format"/>, joined. It makes no span, so any thread may call it.</summary>
  public static string PlainText(string markdown)
  {
    var text = new StringBuilder();
    foreach (var run in Write(markdown, DefaultFontSize, FontAttributes.None))
    {
      text.Append(run.Text);
    }

    return text.ToString();
  }

  /// <summary>The source text of each top-level block, in order, so a long document can show one label per block. Blank lines between blocks are not kept.</summary>
  public static IReadOnlyList<string> SplitBlocks(string markdown)
  {
    ArgumentNullException.ThrowIfNull(markdown);
    var source = markdown.Replace("\r\n", "\n", StringComparison.Ordinal);
    var blocks = new List<string>();
    foreach (var block in Markdown.Parse(source, Pipeline))
    {
      var start = Math.Clamp(block.Span.Start, 0, source.Length);
      var length = Math.Clamp(block.Span.Length, 0, source.Length - start);
      var text = source.Substring(start, length).Trim(LineFeed);
      if (text.Length > 0)
      {
        blocks.Add(text);
      }
    }

    return blocks;
  }

  private static IReadOnlyList<TextRun> Write(string markdown, double fontSize, FontAttributes fontAttributes)
  {
    ArgumentNullException.ThrowIfNull(markdown);
    var source = markdown.Replace("\r\n", "\n", StringComparison.Ordinal);
    var writer = new RunWriter(source, fontSize, fontAttributes);
    foreach (var block in Markdown.Parse(source, Pipeline))
    {
      writer.WriteBlock(block, LinePrefix.None);
    }

    return writer.Runs;
  }

  // HTML and backslashes show as written, and an indented line is not code, as chat text expects.
  private static MarkdownPipeline CreatePipeline()
  {
    var builder = new MarkdownPipelineBuilder().DisableHtml().UsePreciseSourceLocation();
    builder.BlockParsers.TryRemove<IndentedCodeBlockParser>();
    builder.InlineParsers.TryRemove<EscapeInlineParser>();
    return builder.Build();
  }

  private static double HeadingFontSize(double baseFontSize, int level) => level switch
  {
    1 => baseFontSize * 1.35,
    2 => baseFontSize * 1.2,
    3 => baseFontSize * 1.1,
    _ => baseFontSize,
  };

  /// <summary>The text before a line: the quote marker, and the first line's list marker or the indent of the lines after it.</summary>
  private readonly record struct LinePrefix(string First, string Next, bool IsQuote)
  {
    public static LinePrefix None => new(string.Empty, string.Empty, IsQuote: false);

    public LinePrefix Quoted() => new(Next + QuoteMarker, Next + QuoteMarker, IsQuote: true);

    public LinePrefix ListItem(string indent, string marker) => new(Next + indent + marker, Next + indent + new string(' ', marker.Length), IsQuote);

    public LinePrefix Continued() => this with { First = Next };
  }

  /// <summary>The result of <see cref="Parse"/>: the runs of one text, ready for <see cref="ToSpans"/>. It does not change, so threads may share it.</summary>
  public sealed class ParsedText
  {
    internal ParsedText(IReadOnlyList<TextRun> runs, double baseFontSize)
    {
      Runs = runs;
      BaseFontSize = baseFontSize;
    }

    internal IReadOnlyList<TextRun> Runs { get; }

    internal double BaseFontSize { get; }
  }

  internal readonly record struct InlineStyle(FontAttributes Attributes, double FontSize, bool IsCode);

  /// <summary>One span to be: neighbor text of one style. A run with no style is a rule, drawn in its own color.</summary>
  internal sealed class TextRun(string text, InlineStyle? style, Color? textColor = null)
  {
    public StringBuilder Text { get; } = new(text);

    public InlineStyle? Style { get; } = style;

    public Color? TextColor { get; } = textColor;
  }

  // Writes runs, not spans, so the plain text costs no span object and any thread may build it.
  private sealed class RunWriter(string source, double fontSize, FontAttributes baseAttributes)
  {
    private readonly int[] lineStarts = LineStartsOf(source);
    private readonly List<TextRun> runs = [];
    private int lastEndLine = -1;
    private QuoteBlock? lastQuote;
    private InlineStyle? lastTextStyle;

    public IReadOnlyList<TextRun> Runs => runs;

    public void WriteBlock(Block block, LinePrefix prefix)
    {
      switch (block)
      {
        case ListBlock list:
          WriteList(list, prefix);
          break;

        case QuoteBlock quote:
          WriteChildren(quote, prefix.Quoted());
          break;

        case ContainerBlock container:
          WriteChildren(container, prefix);
          break;

        case HeadingBlock heading:
          StartLine(heading, prefix.First);
          var headingStyle = PlainStyle(prefix);
          AddInlines(heading.Inline, headingStyle with { Attributes = headingStyle.Attributes | FontAttributes.Bold, FontSize = HeadingFontSize(fontSize, heading.Level) }, prefix.Next);
          break;

        case ThematicBreakBlock:
          StartLine(block, prefix.First);
          AddRule();
          break;

        // A fence with no lines yet, as while an answer streams, shows nothing.
        case CodeBlock { Lines.Count: 0 } emptyCode:
          lastEndLine = LineOf(Math.Max(emptyCode.Span.End, emptyCode.Span.Start));
          break;

        case CodeBlock code:
          StartLine(code, prefix.First);
          AddText(string.Join(LineFeed + prefix.Next, code.Lines.Lines.Take(code.Lines.Count).Select(line => line.ToString())), PlainStyle(prefix) with { IsCode = true });
          break;

        case LeafBlock { Inline: { } inline } leaf:
          StartLine(leaf, prefix.First);
          AddInlines(inline, PlainStyle(prefix), prefix.Next);
          break;

        case LeafBlock leaf:
          StartLine(leaf, prefix.First);
          AddText(SourceOf(leaf), PlainStyle(prefix));
          break;
      }
    }

    private void WriteChildren(ContainerBlock container, LinePrefix prefix)
    {
      foreach (var child in container)
      {
        WriteBlock(child, prefix);
        prefix = prefix.Continued();
      }
    }

    // The indent comes from the marker's source column, two spaces for each two columns, so a nested item keeps its place.
    private void WriteList(ListBlock list, LinePrefix prefix)
    {
      foreach (var item in list.OfType<ListItemBlock>())
      {
        var column = Math.Max(0, item.Column - QuoteContentColumn(list));
        var indent = new string(' ', column - (column % 2));
        var marker = list.IsOrdered ? item.Order.ToString(CultureInfo.InvariantCulture) + NumberSuffix : BulletMarker;
        var itemPrefix = prefix.ListItem(indent, marker);
        if (item.Count == 0)
        {
          StartLine(item, itemPrefix.First);
          continue;
        }

        foreach (var child in item)
        {
          // A nested list sets its own indent from its own column.
          WriteBlock(child, child is ListBlock ? prefix with { First = prefix.Next } : itemPrefix);
          itemPrefix = itemPrefix.Continued();
        }
      }
    }

    // Inside a quote, the columns of "> " belong to the quote marker, not to the list indent.
    private static int QuoteContentColumn(Block block) => QuoteOf(block) is { } quote ? quote.Column + 2 : 0;

    private InlineStyle PlainStyle(LinePrefix prefix) =>
      new(prefix.IsQuote ? baseAttributes | FontAttributes.Italic : baseAttributes, fontSize, IsCode: false);

    private void AddInlines(ContainerInline? container, InlineStyle style, string nextLinePrefix)
    {
      for (var inline = container?.FirstChild; inline is not null; inline = inline.NextSibling)
      {
        switch (inline)
        {
          case LiteralInline literal:
            AddText(literal.Content.ToString(), style);
            break;

          case CodeInline code:
            AddText(code.Content, style with { IsCode = true });
            break;

          case LineBreakInline:
            AddLine(nextLinePrefix);
            break;

          case EmphasisInline emphasis:
            AddInlines(emphasis, style with { Attributes = style.Attributes | (emphasis.DelimiterCount >= 2 ? FontAttributes.Bold : FontAttributes.Italic) }, nextLinePrefix);
            break;

          case ContainerInline nested:
            AddInlines(nested, style, nextLinePrefix);
            break;

          default:
            AddText(SourceOf(inline), style);
            break;
        }
      }
    }

    // Each blank source line between two blocks stays as an empty line; inside one quote it keeps the quote marker.
    private void StartLine(Block block, string prefix)
    {
      var quote = QuoteOf(block);
      if (runs.Count > 0)
      {
        var blankLines = Math.Max(1, block.Line - lastEndLine) - 1;
        var blankLine = quote is not null && quote == lastQuote ? string.Concat(Enumerable.Repeat(QuoteMarker, QuoteDepthOf(block))) : string.Empty;
        AddPlain(LineFeed + string.Concat(Enumerable.Repeat(blankLine + LineFeed, blankLines)));
      }

      if (prefix.Length > 0)
      {
        AddPlain(prefix);
      }

      lastEndLine = LineOf(Math.Max(block.Span.End, block.Span.Start));
      lastQuote = quote;
    }

    private static QuoteBlock? QuoteOf(Block block)
    {
      for (var parent = block.Parent; parent is not null; parent = parent.Parent)
      {
        if (parent is QuoteBlock quote)
        {
          return quote;
        }
      }

      return null;
    }

    private static int QuoteDepthOf(Block block)
    {
      var depth = 0;
      for (var parent = block.Parent; parent is not null; parent = parent.Parent)
      {
        depth += parent is QuoteBlock ? 1 : 0;
      }

      return depth;
    }

    private void AddLine(string prefix) => AddPlain(LineFeed + prefix);

    // A line break, a blank line or a line prefix has the base style, so a plain paragraph, and a plain document, is one run.
    private void AddPlain(string text) => AddText(text, new InlineStyle(baseAttributes, fontSize, IsCode: false));

    // Neighbor text of one style shares a run, so a plain line is one span.
    private void AddText(string text, InlineStyle style)
    {
      if (text.Length == 0)
      {
        return;
      }

      if (lastTextStyle == style && runs.Count > 0)
      {
        runs[^1].Text.Append(text);
        return;
      }

      runs.Add(new TextRun(text, style));
      lastTextStyle = style;
    }

    private void AddRule()
    {
      runs.Add(new TextRun(RuleText, style: null, Colors.Gray));
      lastTextStyle = null;
    }

    private string SourceOf(MarkdownObject element) =>
      element.Span.Length > 0 && element.Span.End < source.Length ? source.Substring(element.Span.Start, element.Span.Length) : string.Empty;

    private int LineOf(int offset)
    {
      var index = Array.BinarySearch(lineStarts, offset);
      return index >= 0 ? index : ~index - 1;
    }

    private static int[] LineStartsOf(string text)
    {
      var starts = new List<int> { 0 };
      for (var index = 0; index < text.Length; index++)
      {
        if (text[index] == LineFeed)
        {
          starts.Add(index + 1);
        }
      }

      return [.. starts];
    }
  }
}
