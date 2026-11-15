using CodeSoupCafe.Maui.Collections;
using FluentAssertions;

namespace CodeSoupCafe.Maui.Tests.Collections;

public class SortedKeyIndexTests
{
  private static readonly SortedKeyIndex FiveRows = new(["A", "A", "B", "B", "C"]);

  [Fact]
  public void RowAtMapsTheThumbEndsToTheFirstAndLastRow()
  {
    FiveRows.RowAt(0).Should().Be(0);
    FiveRows.RowAt(1).Should().Be(4);
    FiveRows.RowAt(0.5).Should().Be(2);
  }

  [Fact]
  public void RowAtClampsAFractionOutsideTheTrack()
  {
    FiveRows.RowAt(-0.3).Should().Be(0);
    FiveRows.RowAt(1.7).Should().Be(4);
  }

  [Fact]
  public void FractionAtIsTheInverseOfRowAt()
  {
    for (var row = 0; row < FiveRows.Count; row++)
    {
      FiveRows.RowAt(FiveRows.FractionAt(row)).Should().Be(row);
    }
  }

  [Fact]
  public void FirstRowOfRunGivesTheFirstRowWithTheSameKey()
  {
    FiveRows.FirstRowOfRun(1).Should().Be(0);
    FiveRows.FirstRowOfRun(3).Should().Be(2);
    FiveRows.FirstRowOfRun(4).Should().Be(4);
  }

  [Fact]
  public void ARepeatedKeyAfterAnotherKeyStartsANewRun()
  {
    var index = new SortedKeyIndex(["#", "A", "#"]);

    index.FirstRowOfRun(2).Should().Be(2);
  }

  [Fact]
  public void AnEmptyIndexHasNoRows()
  {
    SortedKeyIndex.Empty.Count.Should().Be(0);
    SortedKeyIndex.Empty.RowAt(0.5).Should().Be(-1);
    SortedKeyIndex.Empty.FirstRowOfRun(0).Should().Be(-1);
    SortedKeyIndex.Empty.FractionAt(3).Should().Be(0);
    SortedKeyIndex.Empty.KeyAt(0).Should().BeEmpty();
  }

  [Fact]
  public void AOneRowIndexPutsTheThumbAtTheTop()
  {
    var index = new SortedKeyIndex(["Q"]);

    index.FractionAt(0).Should().Be(0);
    index.RowAt(1).Should().Be(0);
    index.KeyAt(0).Should().Be("Q");
  }

  [Theory]
  [InlineData("apple", "A")]
  [InlineData("Zebra", "Z")]
  [InlineData("Éclair", "E")]
  [InlineData("ñandu", "N")]
  [InlineData("\"Quoted\" agent", "Q")]
  [InlineData("  spaced", "S")]
  [InlineData("42 agents", "#")]
  [InlineData("!!!", "#")]
  [InlineData("", "#")]
  [InlineData(null, "#")]
  public void LetterOfGivesTheUpperCaseBaseLetter(string? title, string expected)
  {
    SortedKeyIndex.LetterOf(title).Should().Be(expected);
  }
}
