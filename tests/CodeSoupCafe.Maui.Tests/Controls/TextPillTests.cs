using CodeSoupCafe.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class TextPillTests
{
  private static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
  {
    ["@seed-key-insights"] = "@Key Insights",
    ["#12"] = "#12 · Sprint planning",
  };

  [Fact]
  public void FindAll_KnownKeysAsWholeWords_AreFound()
  {
    var pills = TextPill.FindAll("ask @seed-key-insights about #12, please", Labels);

    pills.Should().Equal(
      new TextPill(4, "@seed-key-insights", "@Key Insights"),
      new TextPill(29, "#12", "#12 · Sprint planning"));
  }

  [Theory]
  [InlineData("ask @seed-key-insights-old")]
  [InlineData("mail a@seed-key-insights")]
  [InlineData("#120 is another one")]
  public void FindAll_KeyInsideALongerWord_IsNotFound(string text)
  {
    TextPill.FindAll(text, Labels).Should().BeEmpty();
  }

  [Fact]
  public void FindAll_KeyInBracketsOrQuotes_IsFound()
  {
    var pills = TextPill.FindAll("see (#12) and \"@seed-key-insights\"", Labels);

    pills.Should().Equal(
      new TextPill(5, "#12", "#12 · Sprint planning"),
      new TextPill(15, "@seed-key-insights", "@Key Insights"));
  }

  [Fact]
  public void FindAll_NoLabels_FindsNothing()
  {
    TextPill.FindAll("ask @seed-key-insights", null).Should().BeEmpty();
  }

  [Fact]
  public void At_ACharacterInsideAPill_GivesThatPill()
  {
    var pills = TextPill.FindAll("ask @seed-key-insights now", Labels);

    TextPill.At(pills, 4).Should().Be(pills[0]);
    TextPill.At(pills, 21).Should().Be(pills[0]);
    TextPill.At(pills, 22).Should().BeNull();
    TextPill.At(pills, 3).Should().BeNull();
  }
}
