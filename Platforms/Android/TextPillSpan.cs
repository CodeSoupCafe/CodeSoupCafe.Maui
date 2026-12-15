namespace CodeSoupCafe.Maui.Platforms.Android;

using CodeSoupCafe.Maui.Controls;
using global::Android.Graphics;
using global::Android.Text;
using global::Android.Text.Style;
using global::Android.Widget;
using Java.Lang;
using Color = global::Android.Graphics.Color;
using Math = System.Math;
using Paint = global::Android.Graphics.Paint;
using RectF = global::Android.Graphics.RectF;

/// <summary>Draws a key (<see cref="Key"/>) as a rounded pill that shows its label.</summary>
public sealed class TextPillSpan : ReplacementSpan
{
  private readonly string label;
  private readonly Color background;
  private readonly Color foreground;
  private readonly float horizontalPadding;
  private readonly float verticalPadding;
  private readonly float cornerRadius;
  // Weak: the text view keeps its text and so this span, so a strong link would keep the view alive.
  private readonly WeakReference<TextView> textViewReference;

  private TextPillSpan(string key, string label, Color background, Color foreground, float density, TextView textView)
  {
    Key = key;
    this.label = label;
    this.background = background;
    this.foreground = foreground;
    horizontalPadding = TextPill.HorizontalPadding * density;
    verticalPadding = TextPill.VerticalPadding * density;
    cornerRadius = TextPill.CornerRadius * density;
    textViewReference = new WeakReference<TextView>(textView);
  }

  /// <summary>A pill for <paramref name="pill"/> in <paramref name="textView"/>, cut to the view's line width when it draws.</summary>
  public static TextPillSpan Create(TextView textView, TextPill pill, Color background, Color foreground) =>
    new(pill.Key, pill.Label, background, foreground, textView.Resources?.DisplayMetrics?.Density ?? 1f, textView);

  public string Key { get; }

  /// <summary>The pill as last drawn, in the text layout's coordinates. Null before the first draw.</summary>
  public RectF? DrawnBounds { get; private set; }

  /// <summary>The pill under a touch at (<paramref name="x"/>, <paramref name="y"/>) in the view's coordinates, or null.</summary>
  public static TextPillSpan? At(TextView textView, float x, float y)
  {
    if (textView.Layout is null || textView.TextFormatted is not ISpanned spanned)
    {
      return null;
    }

    var layoutX = x - textView.TotalPaddingLeft + textView.ScrollX;
    var layoutY = y - textView.TotalPaddingTop + textView.ScrollY;
    var spans = spanned.GetSpans(0, spanned.Length(), Class.FromType(typeof(TextPillSpan)));
    return spans?.OfType<TextPillSpan>().FirstOrDefault(span => span.DrawnBounds?.Contains(layoutX, layoutY) == true);
  }

  public override int GetSize(Paint paint, ICharSequence? text, int start, int end, Paint.FontMetricsInt? fontMetrics)
  {
    if (fontMetrics is not null)
    {
      var metrics = paint.GetFontMetricsInt();
      fontMetrics.Ascent = metrics!.Ascent;
      fontMetrics.Descent = metrics.Descent;
      fontMetrics.Top = metrics.Top;
      fontMetrics.Bottom = metrics.Bottom;
    }

    return (int)Math.Ceiling(paint.MeasureText(DisplayLabel(paint)) + (2 * horizontalPadding));
  }

  public override void Draw(Canvas canvas, ICharSequence? text, int start, int end, float x, int top, int y, int bottom, Paint paint)
  {
    var shown = DisplayLabel(paint);
    var width = paint.MeasureText(shown) + (2 * horizontalPadding);
    var metrics = paint.GetFontMetrics()!;
    var pill = new RectF(
      x,
      Math.Max(top, y + metrics.Ascent - verticalPadding),
      x + width,
      Math.Min(bottom, y + metrics.Descent + verticalPadding));
    DrawnBounds = pill;

    var originalColor = paint.Color;
    paint.Color = background;
    canvas.DrawRoundRect(pill, cornerRadius, cornerRadius, paint);
    paint.Color = foreground;
    canvas.DrawText(shown, x + horizontalPadding, y, paint);
    paint.Color = originalColor;
  }

  /// <summary>A label wider than the line is cut and ends with an ellipsis.</summary>
  private string DisplayLabel(Paint paint)
  {
    // The width is read at each measure, so a label is cut right after the first layout and after a rotation.
    var lineWidth = textViewReference.TryGetTarget(out var textView) ? textView.Width - textView.TotalPaddingLeft - textView.TotalPaddingRight : 0;
    var room = lineWidth - (2 * horizontalPadding);
    if (room <= 0 || paint.MeasureText(label) <= room)
    {
      return label;
    }

    var count = paint.BreakText(label, true, room - paint.MeasureText(TextPill.Ellipsis), null);
    return label[..Math.Max(0, count)] + TextPill.Ellipsis;
  }
}
