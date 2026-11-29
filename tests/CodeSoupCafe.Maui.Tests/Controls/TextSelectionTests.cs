using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

/// <summary>Spec 364: a selection carries its start index; the text after it is read only when a row asks.</summary>
public class TextSelectionTests
{
  [Fact]
  public void TextFromSelectionStart_ReadsTheSourceAtTheStart()
  {
    var source = new FakeSource("one two three");

    new TextSelection("two", 4, source).TextFromSelectionStart().Should().Be("two three");
    source.ReadIndexes.Should().Equal(4);
  }

  [Fact]
  public void TextFromSelectionStart_WithoutASource_IsTheSelection()
  {
    new TextSelection("the whole text", 0).TextFromSelectionStart().Should().Be("the whole text");
  }

  [Fact]
  public void TextFromSelectionStart_WithAnUnknownStart_IsTheSelectionAndReadsNothing()
  {
    var source = new FakeSource("one two three");

    new TextSelection("two", -1, source).TextFromSelectionStart().Should().Be("two");
    source.ReadIndexes.Should().BeEmpty();
  }

  [Fact]
  public void TextFrom_PlainText_IsTheTextFromTheIndex()
  {
    new SelectableLabel { Text = "one two three" }.TextFrom(4).Should().Be("two three");
  }

  [Fact]
  public void TextFrom_FormattedText_CountsInTheJoinedSpans()
  {
    var label = new SelectableLabel { FormattedText = new FormattedString { Spans = { new Span { Text = "Title\n" }, new Span { Text = "body text" } } } };

    label.TextFrom(6).Should().Be("body text");
    label.RenderedText.Should().Be("Title\nbody text");
  }

  [Fact]
  public void TextFrom_AtOrPastTheEnd_IsEmpty()
  {
    var label = new SelectableLabel { Text = "abc" };

    label.TextFrom(3).Should().BeEmpty();
    label.TextFrom(10).Should().BeEmpty();
  }

  [Fact]
  public void TextFrom_NegativeIndex_Throws()
  {
    var act = () => new SelectableLabel { Text = "abc" }.TextFrom(-1);

    act.Should().Throw<ArgumentOutOfRangeException>();
  }

  [Fact]
  public void CreateSelection_CarriesTheLabelAndItsBindingContext()
  {
    var context = new object();
    var label = new SelectableLabel { Text = "one two", BindingContext = context };

    var selection = label.CreateSelection("two", 4);

    selection.Should().Be(new TextSelection("two", 4, label, context));
  }

  private sealed class FakeSource(string text) : ITextSelectionSource
  {
    public List<int> ReadIndexes { get; } = [];

    public void SelectAll()
    {
    }

    public string TextFrom(int index)
    {
      ReadIndexes.Add(index);
      return text[index..];
    }
  }
}
