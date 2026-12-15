namespace CodeSoupCafe.Maui.Platforms.iOS;

using CodeSoupCafe.Maui.Controls;
using CoreGraphics;
using Foundation;
using UIKit;

/// <summary>TextKit 1 layout that draws each pill over the space its key takes.</summary>
public sealed class TextPillLayoutManager : NSLayoutManager
{
  // Weak: the text storage keeps this object, and the source keeps the text view, so a strong link would leak the view.
  private readonly WeakReference<ITextPillSource> sourceReference;
  private readonly TextPillGlyphDelegate glyphDelegate;

  private TextPillLayoutManager(ITextPillSource source)
  {
    sourceReference = new WeakReference<ITextPillSource>(source);
    // The layout manager holds its delegate weakly, so this field keeps it alive.
    glyphDelegate = new TextPillGlyphDelegate(source);
    Delegate = glyphDelegate;
  }

  /// <summary>Moves <paramref name="textView"/> to TextKit 1 and puts a pill layout manager in place.</summary>
  public static TextPillLayoutManager Install(UITextView textView, ITextPillSource source)
  {
    // Reading LayoutManager moves the view to TextKit 1, so the custom layout manager can take its place.
    var original = textView.LayoutManager;
    var layoutManager = new TextPillLayoutManager(source) { AllowsNonContiguousLayout = original.AllowsNonContiguousLayout };
    textView.TextContainer.ReplaceLayoutManager(layoutManager);
    return layoutManager;
  }

  /// <summary>The font of the character at <paramref name="characterIndex"/>, or the view's font past the end.</summary>
  public static UIFont FontAt(UITextView textView, int characterIndex)
  {
    var storage = textView.TextStorage;
    var font = characterIndex < storage.Length
      ? storage.GetAttribute(UIStringAttributeKey.Font, characterIndex, out _) as UIFont
      : null;
    return font ?? textView.Font ?? UIFont.SystemFontOfSize(UIFont.SystemFontSize);
  }

  /// <summary>Makes every glyph again, so pills that came or went show.</summary>
  public void Redraw()
  {
    var all = new NSRange(0, TextStorage?.Length ?? 0);
    InvalidateGlyphs(all, 0);
    InvalidateLayout(all);
    InvalidateDisplayForCharacterRange(all);
  }

  /// <summary>The label, cut with an ellipsis when it is wider than the line.</summary>
  public static string DisplayLabel(TextPill pill, UIFont font, NSTextContainer container)
  {
    var room = container.Size.Width - (2 * container.LineFragmentPadding) - (2 * TextPill.HorizontalPadding);
    if (room <= 0 || Measure(pill.Label, font) <= room)
    {
      return pill.Label;
    }

    for (var length = pill.Label.Length - 1; length > 0; length--)
    {
      var shortened = pill.Label[..length] + TextPill.Ellipsis;
      if (Measure(shortened, font) <= room)
      {
        return shortened;
      }
    }

    return TextPill.Ellipsis;
  }

  public static nfloat PillWidth(TextPill pill, UIFont font, NSTextContainer container) =>
    Measure(DisplayLabel(pill, font, container), font) + (2 * TextPill.HorizontalPadding);

  public static nfloat Measure(string text, UIFont font) =>
    new NSString(text).GetSizeUsingAttributes(new UIStringAttributes { Font = font }).Width;

  /// <summary>The pill's box in the text container's coordinates, or null when the pill has no glyph.</summary>
  public CGRect? PillRect(TextPill pill, UIFont font, NSTextContainer container)
  {
    var glyphRange = GetGlyphRange(new NSRange(pill.Start, pill.Key.Length));
    if (glyphRange.Length == 0)
    {
      return null;
    }

    var glyphIndex = (nuint)glyphRange.Location;
    var lineRect = GetLineFragmentRect(glyphIndex);
    var location = GetLocationForGlyph(glyphIndex);
    var baseline = lineRect.Y + location.Y;
    return new CGRect(
      lineRect.X + location.X,
      baseline - font.Ascender - TextPill.VerticalPadding,
      PillWidth(pill, font, container),
      font.Ascender - font.Descender + (2 * TextPill.VerticalPadding));
  }

  public override void ProcessEditing(NSTextStorage textStorage, NSTextStorageEditActions editMask, NSRange newCharacterRange, nint delta, NSRange invalidatedCharacterRange)
  {
    if ((editMask & NSTextStorageEditActions.Characters) != 0 && sourceReference.TryGetTarget(out var source))
    {
      source.OnCharactersEdited(textStorage.Value, newCharacterRange, delta);
    }

    base.ProcessEditing(textStorage, editMask, newCharacterRange, delta, invalidatedCharacterRange);
  }

  public override void DrawGlyphs(NSRange glyphsToShow, CGPoint origin)
  {
    base.DrawGlyphs(glyphsToShow, origin);
    if (!sourceReference.TryGetTarget(out var source) || TextContainers is not { Length: > 0 } containers)
    {
      return;
    }

    foreach (var pill in source.Pills)
    {
      var glyphRange = GetGlyphRange(new NSRange(pill.Start, pill.Key.Length));
      if (glyphRange.Length == 0
        || glyphRange.Location >= glyphsToShow.Location + glyphsToShow.Length
        || glyphRange.Location + glyphRange.Length <= glyphsToShow.Location)
      {
        continue;
      }

      var font = source.FontAt(pill.Start);
      if (PillRect(pill, font, containers[0]) is not { } box)
      {
        continue;
      }

      var pillRect = new CGRect(origin.X + box.X, origin.Y + box.Y, box.Width, box.Height);
      source.PillColor.SetFill();
      UIBezierPath.FromRoundedRect(pillRect, TextPill.CornerRadius).Fill();
      new NSString(DisplayLabel(pill, font, containers[0])).DrawString(
        new CGPoint(pillRect.X + TextPill.HorizontalPadding, pillRect.Y + TextPill.VerticalPadding),
        new UIStringAttributes { Font = font, ForegroundColor = source.PillTextColor });
    }
  }
}
