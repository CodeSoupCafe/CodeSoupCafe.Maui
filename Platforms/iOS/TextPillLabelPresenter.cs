namespace CodeSoupCafe.Maui.Platforms.iOS;

using System.Runtime.CompilerServices;
using CodeSoupCafe.Maui.Controls;
using Foundation;
using Microsoft.Maui.Platform;
using UIKit;

/// <summary>Shows the keys in a <see cref="SelectableLabel"/> as pills, and runs its command when the user taps one.</summary>
public sealed class TextPillLabelPresenter : ITextPillSource
{
  // The table holds a presenter only while its text view lives; the presenter's link back to the view does not keep the view alive.
  private static readonly ConditionalWeakTable<UITextView, TextPillLabelPresenter> presenters = new();

  private readonly UITextView textView;
  private readonly TextPillLayoutManager layoutManager;
  private readonly TextPillTapRecognizer tapRecognizer;
  private WeakReference<SelectableLabel> labelReference;
  private IReadOnlyDictionary<string, string>? labels;
  private IReadOnlyList<TextPill> pills = [];

  private TextPillLabelPresenter(UITextView textView, SelectableLabel label)
  {
    this.textView = textView;
    labelReference = new WeakReference<SelectableLabel>(label);
    layoutManager = TextPillLayoutManager.Install(textView, this);
    tapRecognizer = new TextPillTapRecognizer(textView, this);
  }

  public IReadOnlyList<TextPill> Pills => pills;

  public UIColor PillColor { get; private set; } = UIColor.Clear;

  public UIColor PillTextColor { get; private set; } = UIColor.Black;

  /// <summary>Mapper entry for the pill properties. A label with no pill labels keeps the plain text view.</summary>
  public static void Map(UITextView textView, SelectableLabel label)
  {
    if (!presenters.TryGetValue(textView, out var presenter))
    {
      if (label.PillLabels is not { Count: > 0 })
      {
        return;
      }

      presenter = new TextPillLabelPresenter(textView, label);
      presenters.Add(textView, presenter);
    }

    presenter.Show(label);
  }

  /// <summary>True when the text in <paramref name="textView"/> shows a pill now.</summary>
  public static bool HasPills(UITextView textView) => presenters.TryGetValue(textView, out var presenter) && presenter.pills.Count > 0;

  /// <summary>How much wider the pills make the text than its keys, so the label can hug its longest line.</summary>
  public static nfloat ExtraWidth(UITextView textView)
  {
    if (!presenters.TryGetValue(textView, out var presenter))
    {
      return 0;
    }

    nfloat extra = 0;
    foreach (var pill in presenter.pills)
    {
      var font = presenter.FontAt(pill.Start);
      extra += nfloat.Max(0, TextPillLayoutManager.PillWidth(pill, font, textView.TextContainer) - TextPillLayoutManager.Measure(pill.Key, font));
    }

    return extra;
  }

  /// <summary>Any handler change retires the text view, so its pills stop with it.</summary>
  public static void Disconnect(UITextView textView)
  {
    if (presenters.TryGetValue(textView, out var presenter))
    {
      presenter.tapRecognizer.Detach();
      presenters.Remove(textView);
    }
  }

  public UIFont FontAt(int characterIndex) => TextPillLayoutManager.FontAt(textView, characterIndex);

  // Each new text gets its own pills before its glyphs are made.
  public void OnCharactersEdited(string text, NSRange newRange, nint delta)
  {
    pills = TextPill.FindAll(text, labels);
    UpdateTouches();
  }

  public void OnPillTapped(string key)
  {
    if (labelReference.TryGetTarget(out var label))
    {
      label.RaisePillTapped(key);
    }
  }

  private void Show(SelectableLabel label)
  {
    labelReference = new WeakReference<SelectableLabel>(label);
    labels = label.PillLabels;
    PillColor = label.PillColor.ToPlatform();
    PillTextColor = label.PillTextColor.ToPlatform();
    var hadPills = pills.Count > 0;
    pills = TextPill.FindAll(textView.TextStorage.Value, labels);
    UpdateTouches();
    if (pills.Count == 0 && !hadPills)
    {
      return;
    }

    layoutManager.Redraw();
    ((IView)label).InvalidateMeasure();
  }

  // Only a text that shows a pill takes touches; any other text lets a tap reach the row behind it.
  private void UpdateTouches()
  {
    if (labelReference.TryGetTarget(out var label))
    {
      textView.UserInteractionEnabled = SelectableLabelHandler.TakesTouches(label, pills.Count > 0);
    }
  }
}
