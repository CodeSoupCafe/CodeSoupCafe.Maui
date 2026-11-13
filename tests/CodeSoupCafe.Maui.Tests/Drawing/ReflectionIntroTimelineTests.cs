using CodeSoupCafe.Maui.Drawing;

namespace CodeSoupCafe.Maui.Tests.Drawing;

public class ReflectionIntroTimelineTests
{
  [Fact]
  public void ProgressOne_IsTheRestingFrame()
  {
    ReflectionIntroTimeline.ContentOpacity(1).Should().Be(1);
    ReflectionIntroTimeline.Wash(1).Should().Be(0);
    ReflectionIntroTimeline.Glow(1).Should().Be(0);
    ReflectionIntroTimeline.Reveal(1).Should().Be(1);
  }

  [Fact]
  public void ProgressZero_ShowsNothing()
  {
    ReflectionIntroTimeline.ContentOpacity(0).Should().Be(0);
    ReflectionIntroTimeline.Glow(0).Should().Be(0);
    ReflectionIntroTimeline.Reveal(0).Should().Be(0);
  }

  [Fact]
  public void Glow_PeaksEarlyAndThenFades()
  {
    ReflectionIntroTimeline.Glow(0.2f).Should().Be(1);
    ReflectionIntroTimeline.Glow(0.6f).Should().BeInRange(0.01f, 0.99f);
  }

  [Fact]
  public void Reveal_StartsAfterTheContentIsMostlyIn()
  {
    ReflectionIntroTimeline.Reveal(0.35f).Should().Be(0);
    ReflectionIntroTimeline.ContentOpacity(0.35f).Should().BeGreaterThan(0.6f);
  }

  [Theory]
  [InlineData(-0.5f)]
  [InlineData(1.5f)]
  public void OutOfRangeProgress_IsClamped(float progress)
  {
    ReflectionIntroTimeline.ContentOpacity(progress).Should().BeInRange(0, 1);
    ReflectionIntroTimeline.Wash(progress).Should().BeInRange(0, 1);
    ReflectionIntroTimeline.Glow(progress).Should().BeInRange(0, 1);
    ReflectionIntroTimeline.Reveal(progress).Should().BeInRange(0, 1);
  }
}
