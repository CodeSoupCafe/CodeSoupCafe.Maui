namespace CodeSoupCafe.Maui.Platforms.iOS;

using CodeSoupCafe.Maui.Controls;
using Foundation;
using UIKit;

/// <summary>The pills of one text view, for <see cref="TextPillLayoutManager"/>, <see cref="TextPillGlyphDelegate"/> and <see cref="TextPillTapRecognizer"/>.</summary>
public interface ITextPillSource
{
  IReadOnlyList<TextPill> Pills { get; }

  UIColor PillColor { get; }

  UIColor PillTextColor { get; }

  UIFont FontAt(int characterIndex);

  /// <summary>Called by the layout manager for every text edit, before the glyphs are made again.</summary>
  void OnCharactersEdited(string text, NSRange newRange, nint delta);

  /// <summary>Called by <see cref="TextPillTapRecognizer"/> when the user taps a pill.</summary>
  void OnPillTapped(string key);
}
