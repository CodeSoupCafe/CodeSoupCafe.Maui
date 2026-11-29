namespace CodeSoupCafe.Maui.Controls;

/// <summary>The selectable text a selection came from.</summary>
public interface ITextSelectionSource
{
  /// <summary>Selects the whole text. The new selection opens the menu again.</summary>
  void SelectAll();

  /// <summary>The rendered text from an index to the end. Empty when the index is past the end.</summary>
  string TextFrom(int index);
}
