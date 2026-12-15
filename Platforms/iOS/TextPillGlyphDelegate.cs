namespace CodeSoupCafe.Maui.Platforms.iOS;

using System.Runtime.InteropServices;
using CodeSoupCafe.Maui.Controls;
using CoreGraphics;
using Foundation;
using UIKit;

/// <summary>Makes the first character of a pill's key one glyph as wide as the pill, and hides the rest of the key.</summary>
public sealed class TextPillGlyphDelegate : NSLayoutManagerDelegate
{
  private readonly WeakReference<ITextPillSource> sourceReference;

  public TextPillGlyphDelegate(ITextPillSource source)
  {
    sourceReference = new WeakReference<ITextPillSource>(source);
  }

  public override nuint ShouldGenerateGlyphs(NSLayoutManager layoutManager, IntPtr glyphBuffer, IntPtr properties, IntPtr characterIndexes, UIFont font, NSRange glyphRange)
  {
    if (!sourceReference.TryGetTarget(out var source) || source.Pills.Count == 0)
    {
      return 0;
    }

    var count = (int)glyphRange.Length;
    var size = IntPtr.Size;
    var changedProperties = Marshal.AllocHGlobal(count * size);
    try
    {
      var changed = false;
      for (var index = 0; index < count; index++)
      {
        var characterIndex = (int)Marshal.ReadIntPtr(characterIndexes, index * size);
        var property = Marshal.ReadIntPtr(properties, index * size);
        if (TextPill.At(source.Pills, characterIndex) is { } pill)
        {
          property = (IntPtr)(long)(characterIndex == pill.Start ? NSGlyphProperty.ControlCharacter : NSGlyphProperty.Null);
          changed = true;
        }

        Marshal.WriteIntPtr(changedProperties, index * size, property);
      }

      if (!changed)
      {
        return 0;
      }

      layoutManager.SetGlyphs(glyphBuffer, changedProperties, characterIndexes, font, glyphRange);
      return (nuint)glyphRange.Length;
    }
    finally
    {
      Marshal.FreeHGlobal(changedProperties);
    }
  }

  public override NSControlCharacterAction ShouldUseAction(NSLayoutManager layoutManager, NSControlCharacterAction action, nuint characterIndex) =>
    sourceReference.TryGetTarget(out var source) && TextPill.At(source.Pills, (int)characterIndex) is { } pill && pill.Start == (int)characterIndex
      ? NSControlCharacterAction.Whitespace
      : action;

  public override CGRect GetBoundingBox(NSLayoutManager layoutManager, nuint glyphIndex, NSTextContainer textContainer, CGRect proposedRect, CGPoint glyphPosition, nuint characterIndex)
  {
    if (!sourceReference.TryGetTarget(out var source) || TextPill.At(source.Pills, (int)characterIndex) is not { } pill)
    {
      return CGRect.Empty;
    }

    // The width is the advance. A zero origin and the line's own height keep the line as tall as the others.
    var width = TextPillLayoutManager.PillWidth(pill, source.FontAt(pill.Start), textContainer);
    return new CGRect(0, 0, width, proposedRect.Height);
  }
}
