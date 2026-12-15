using CodeSoupCafe.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class CountBadgeTests
{
  [Theory]
  [InlineData(1, "1")]
  [InlineData(12, "12")]
  [InlineData(99, "99")]
  [InlineData(100, "99+")]
  [InlineData(2500, "99+")]
  public void TextFor_ShowsTheCount_UpToTheLimit(int count, string expected)
  {
    CountBadge.TextFor(count).Should().Be(expected);
  }

  [Fact]
  public void Count_Zero_HidesTheBadge_AndACountShowsIt()
  {
    var badge = new CountBadge();
    badge.IsVisible.Should().BeFalse();

    badge.Count = 3;
    badge.IsVisible.Should().BeTrue();

    badge.Count = 0;
    badge.IsVisible.Should().BeFalse();
  }
}
