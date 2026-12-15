namespace CodeSoupCafe.Maui.Platforms.Android;

using System.Runtime.CompilerServices;
using CodeSoupCafe.Maui.Controls;
using global::Android.Text;
using global::Android.Widget;
using Java.Lang;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using AView = global::Android.Views.View;
using Color = global::Android.Graphics.Color;

/// <summary>Shows the keys in a <see cref="SelectableLabel"/> as pills, and runs its command when the user taps one.</summary>
public sealed class TextPillLabelPresenter : Java.Lang.Object, ITextWatcher
{
  private static readonly ConditionalWeakTable<TextView, TextPillLabelPresenter> presenters = new();

  private readonly TextView textView;
  private readonly TextPillTapTracker tapTracker = new();
  private WeakReference<SelectableLabel> labelReference;
  private IReadOnlyDictionary<string, string>? labels;
  private Color background;
  private Color foreground;

  private TextPillLabelPresenter(TextView textView, SelectableLabel label)
  {
    this.textView = textView;
    labelReference = new WeakReference<SelectableLabel>(label);
    // With a text watcher, each new text becomes editable, so the pills can go on it in AfterTextChanged.
    textView.AddTextChangedListener(this);
    textView.Touch += OnTouch;
    label.HandlerChanging += OnHandlerChanging;
  }

  public static void Register()
  {
    foreach (var key in new[] { nameof(SelectableLabel.PillLabels), nameof(SelectableLabel.PillColor), nameof(SelectableLabel.PillTextColor) })
    {
      LabelHandler.Mapper.AppendToMapping(key, Map);
    }
  }

  private static void Map(ILabelHandler handler, ILabel view)
  {
    if (view is not SelectableLabel label || handler.PlatformView is not TextView textView)
    {
      return;
    }

    if (!presenters.TryGetValue(textView, out var presenter))
    {
      // A label with no pills keeps the plain TextView.
      if (label.PillLabels is not { Count: > 0 })
      {
        return;
      }

      presenter = new TextPillLabelPresenter(textView, label);
      presenters.Add(textView, presenter);
    }

    presenter.Show(label);
  }

  public void AfterTextChanged(IEditable? editable)
  {
    if (editable is not null)
    {
      Apply(editable);
    }
  }

  public void BeforeTextChanged(ICharSequence? text, int start, int count, int after)
  {
  }

  public void OnTextChanged(ICharSequence? text, int start, int before, int count)
  {
  }

  private void Show(SelectableLabel label)
  {
    labelReference = new WeakReference<SelectableLabel>(label);
    labels = label.PillLabels;
    background = label.PillColor.ToPlatform();
    foreground = label.PillTextColor.ToPlatform();
    if (textView.TextFormatted is IEditable editable)
    {
      Apply(editable);
    }
    else
    {
      // The text was set before the watcher came; setting it again makes it editable.
      textView.SetText(textView.TextFormatted, TextView.BufferType.Spannable);
    }

    ((IView)label).InvalidateMeasure();
  }

  private void Apply(ISpannable text)
  {
    var old = text.GetSpans(0, text.Length(), Class.FromType(typeof(TextPillSpan)))?.OfType<TextPillSpan>() ?? [];
    foreach (var span in old)
    {
      text.RemoveSpan(span);
    }

    foreach (var pill in TextPill.FindAll(text.ToString(), labels))
    {
      text.SetSpan(TextPillSpan.Create(textView, pill, background, foreground), pill.Start, pill.End, SpanTypes.ExclusiveExclusive);
    }
  }

  private void OnTouch(object? sender, AView.TouchEventArgs e)
  {
    e.Handled = e.Event is { } motionEvent
      && tapTracker.OnTouch(textView, motionEvent, key =>
      {
        if (labelReference.TryGetTarget(out var label))
        {
          label.RaisePillTapped(key);
        }
      });
  }

  // Any handler change retires this TextView, so nothing may keep the label and the view alive.
  private void OnHandlerChanging(object? sender, HandlerChangingEventArgs e)
  {
    if (sender is SelectableLabel label)
    {
      label.HandlerChanging -= OnHandlerChanging;
    }

    textView.RemoveTextChangedListener(this);
    textView.Touch -= OnTouch;
    presenters.Remove(textView);
  }
}
