namespace CodeSoupCafe.Maui.Controls;

/// <summary>Decides whether a drag across content is a long, mostly horizontal swipe to the next or previous item.</summary>
public static class TabSwipeGesture
{
  /// <summary>Horizontal travel, in device-independent units, before a drag counts as a swipe.</summary>
  public const double MinimumDistance = 80;

  /// <summary>Horizontal travel must be at least this many times the vertical travel.</summary>
  public const double HorizontalDominanceRatio = 2;

  /// <param name="deltaX">Finger travel from down to up. Negative when the finger moves left.</param>
  /// <param name="deltaY">Finger travel from down to up. Negative when the finger moves up.</param>
  /// <returns>Left or Right for a swipe; null for any other drag.</returns>
  public static SwipeDirection? DirectionOf(double deltaX, double deltaY)
  {
    if (Math.Abs(deltaX) < MinimumDistance || Math.Abs(deltaX) < HorizontalDominanceRatio * Math.Abs(deltaY))
    {
      return null;
    }

    return deltaX < 0 ? SwipeDirection.Left : SwipeDirection.Right;
  }
}
