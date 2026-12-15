namespace CodeSoupCafe.Maui.Platforms.Android;

using global::Android.Views;
using global::Android.Widget;

/// <summary>Follows one touch on a pill. A touch that starts on a pill belongs to the pill, so the text does not select or move its cursor.</summary>
public sealed class TextPillTapTracker
{
  private bool ownsTouch;
  private string? pressedKey;
  private float downX;
  private float downY;

  /// <summary>True when the pill takes this touch event. <paramref name="tapped"/> gets the key on a tap.</summary>
  public bool OnTouch(TextView textView, MotionEvent motionEvent, Action<string> tapped)
  {
    if (motionEvent.ActionMasked == MotionEventActions.Down)
    {
      pressedKey = TextPillSpan.At(textView, motionEvent.GetX(), motionEvent.GetY())?.Key;
      ownsTouch = pressedKey is not null;
      downX = motionEvent.GetX();
      downY = motionEvent.GetY();
      return ownsTouch;
    }

    if (!ownsTouch)
    {
      return false;
    }

    switch (motionEvent.ActionMasked)
    {
      case MotionEventActions.Move:
        // A drag is not a tap. The touch stays with the pill to its end.
        var slop = ViewConfiguration.Get(textView.Context)?.ScaledTouchSlop ?? 0;
        if (Math.Abs(motionEvent.GetX() - downX) > slop || Math.Abs(motionEvent.GetY() - downY) > slop)
        {
          pressedKey = null;
        }

        break;

      case MotionEventActions.Up:
        if (pressedKey is { } key && TextPillSpan.At(textView, motionEvent.GetX(), motionEvent.GetY())?.Key == key)
        {
          tapped(key);
        }

        Reset();
        break;

      case MotionEventActions.Cancel:
        Reset();
        break;
    }

    return true;
  }

  private void Reset()
  {
    ownsTouch = false;
    pressedKey = null;
  }
}
