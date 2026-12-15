namespace CodeSoupCafe.Maui.Platforms.iOS;

using CodeSoupCafe.Maui.Controls;
using CoreGraphics;
using UIKit;

/// <summary>A tap on a pill in a text view. Other taps on the view, and on the views behind it, wait until this one fails, so a pill tap does only one thing.</summary>
public sealed class TextPillTapRecognizer : UIGestureRecognizerDelegate
{
  // Weak both ways: the text view keeps the recognizer and its target, so a strong link to the view or the source would leak the view.
  private readonly WeakReference<UITextView> textViewReference;
  private readonly WeakReference<ITextPillSource> sourceReference;
  private readonly UITapGestureRecognizer recognizer;

  public TextPillTapRecognizer(UITextView textView, ITextPillSource source)
  {
    textViewReference = new WeakReference<UITextView>(textView);
    sourceReference = new WeakReference<ITextPillSource>(source);
    recognizer = new UITapGestureRecognizer(OnTapped) { Delegate = this, CancelsTouchesInView = true };
    textView.AddGestureRecognizer(recognizer);
  }

  public void Detach()
  {
    if (textViewReference.TryGetTarget(out var textView))
    {
      textView.RemoveGestureRecognizer(recognizer);
    }
  }

  public override bool ShouldBegin(UIGestureRecognizer gestureRecognizer) => PillUnder(gestureRecognizer) is not null;

  public override bool ShouldBeRequiredToFailBy(UIGestureRecognizer gestureRecognizer, UIGestureRecognizer otherGestureRecognizer) =>
    otherGestureRecognizer is UITapGestureRecognizer && otherGestureRecognizer != recognizer;

  private void OnTapped()
  {
    if (recognizer.State == UIGestureRecognizerState.Recognized
      && PillUnder(recognizer) is { } pill
      && sourceReference.TryGetTarget(out var source))
    {
      source.OnPillTapped(pill.Key);
    }
  }

  private TextPill? PillUnder(UIGestureRecognizer gestureRecognizer)
  {
    if (!textViewReference.TryGetTarget(out var textView)
      || !sourceReference.TryGetTarget(out var source)
      || source.Pills.Count == 0
      || textView.TextContainer.LayoutManager is not TextPillLayoutManager layoutManager)
    {
      return null;
    }

    var point = gestureRecognizer.LocationInView(textView);
    var inset = textView.TextContainerInset;
    var containerPoint = new CGPoint(point.X - inset.Left, point.Y - inset.Top);
    foreach (var pill in source.Pills)
    {
      if (layoutManager.PillRect(pill, source.FontAt(pill.Start), textView.TextContainer) is { } box && box.Contains(containerPoint))
      {
        return pill;
      }
    }

    return null;
  }
}
