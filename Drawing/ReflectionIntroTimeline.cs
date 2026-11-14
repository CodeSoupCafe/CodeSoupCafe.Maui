namespace CodeSoupCafe.Maui.Drawing;

/// <summary>Maps intro progress (0 to 1) to the fade, wash, glow and reflection reveal. Progress 1 is the resting frame.</summary>
public static class ReflectionIntroTimeline
{
  private const float ContentLength = 0.55f;
  private const float WashStart = 0.1f;
  private const float WashLength = 0.6f;
  private const float GlowPeak = 0.2f;
  private const float RevealStart = 0.35f;
  private const float SlideLength = 0.7f;

  /// <summary>Opacity of the mascot and the text.</summary>
  public static float ContentOpacity(float progress) => SmoothStep(progress / ContentLength);

  /// <summary>How far the mascot and the text are tinted toward white.</summary>
  public static float Wash(float progress) => 1 - SmoothStep((progress - WashStart) / WashLength);

  /// <summary>Strength of the bright halo around the mascot and the text. It peaks early and then fades out.</summary>
  public static float Glow(float progress) =>
    progress < GlowPeak ? SmoothStep(progress / GlowPeak) : 1 - SmoothStep((progress - GlowPeak) / (1 - GlowPeak));

  /// <summary>How much of the reflection shows, from the surface line down.</summary>
  public static float Reveal(float progress) => SmoothStep((progress - RevealStart) / (1 - RevealStart));

  /// <summary>How much of the slide distance the text still has to travel to the right. It eases out, so the text settles gently.</summary>
  public static float TextSlide(float progress)
  {
    var remaining = 1 - Math.Clamp(progress / SlideLength, 0f, 1f);
    return remaining * remaining * remaining;
  }

  private static float SmoothStep(float value)
  {
    var clamped = Math.Clamp(value, 0f, 1f);
    return clamped * clamped * (3 - 2 * clamped);
  }
}
