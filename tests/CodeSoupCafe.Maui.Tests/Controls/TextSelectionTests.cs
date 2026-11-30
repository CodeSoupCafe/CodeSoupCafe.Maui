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

  // Spec 369: a document shown as rows; Read from here goes on past the row and Select all acts on the document.
  [Fact]
  public void TextFromSelectionStart_InAScope_ContinuesWithTheRowsAfter()
  {
    var source = new FakeSource("one two");
    var row = new FakeScope(after: "three\n\nfour", whole: "one two\n\nthree\n\nfour");

    new TextSelection("two", 4, source, row).TextFromSelectionStart().Should().Be("two\n\nthree\n\nfour");
  }

  [Fact]
  public void TextFromSelectionStart_InAScope_OnTheLastRow_EndsWithTheRow()
  {
    var row = new FakeScope(after: string.Empty, whole: "one two");

    new TextSelection("two", 4, new FakeSource("one two"), row).TextFromSelectionStart().Should().Be("two");
  }

  [Fact]
  public void SelectedTextInScope_WholeRowSelected_IsTheWholeDocument()
  {
    var row = new FakeScope(after: "second", whole: "first\n\nsecond");

    new TextSelection("first", 0, new FakeSource("first"), row, IsWholeSource: true).SelectedTextInScope().Should().Be("first\n\nsecond");
  }

  [Fact]
  public void SelectedTextInScope_PartOfARow_IsTheSelection()
  {
    var row = new FakeScope(after: "second", whole: "first\n\nsecond");

    new TextSelection("irst", 1, new FakeSource("first"), row).SelectedTextInScope().Should().Be("irst");
  }

  [Fact]
  public void SelectedTextInScope_WithoutAScope_IsTheSelection()
  {
    new TextSelection("first", 0, new FakeSource("first"), new object(), IsWholeSource: true).SelectedTextInScope().Should().Be("first");
  }

  [Fact]
  public void CreateSelection_AfterSelectAll_OverTheWholeText_IsAWholeSourceSelection()
  {
    var label = new SelectableLabel { Text = "one two" };

    label.SelectAll();

    label.CreateSelection("one two", 0).IsWholeSource.Should().BeTrue();
    label.CreateSelection("one two", 0).IsWholeSource.Should().BeTrue("a scroll reports the same selection again");
  }

  [Fact]
  public void CreateSelection_AWholeShortTextSelectedByHand_IsNotAWholeSourceSelection()
  {
    var label = new SelectableLabel { Text = "Overview" };

    label.CreateSelection("Overview", 0).IsWholeSource.Should().BeFalse();
  }

  [Fact]
  public void CreateSelection_ASmallerSelectionAfterSelectAll_EndsTheSelectAll()
  {
    var label = new SelectableLabel { Text = "one two" };
    label.SelectAll();

    label.CreateSelection("one", 0).IsWholeSource.Should().BeFalse();
    label.CreateSelection("one two", 0).IsWholeSource.Should().BeFalse();
  }

  [Fact]
  public void CreateSelection_AfterTheSelectionClears_EndsTheSelectAll()
  {
    var label = new SelectableLabel { Text = "one two" };
    label.SelectAll();

    label.RaiseSelectionCleared();

    label.CreateSelection("one two", 0).IsWholeSource.Should().BeFalse();
  }

  [Fact]
  public void CreateSelection_CountsACarriageReturnPairAsOneCharacter()
  {
    var label = new SelectableLabel { Text = "one\r\ntwo" };
    label.SelectAll();

    label.CreateSelection("one\ntwo", 0).IsWholeSource.Should().BeTrue();
  }

  private sealed class FakeScope(string after, string whole) : ITextSelectionScope
  {
    public string TextAfterRow() => after;

    public string WholeText() => whole;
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
