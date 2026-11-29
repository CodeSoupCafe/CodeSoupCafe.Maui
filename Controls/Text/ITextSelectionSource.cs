namespace CodeSoupCafe.Maui.Controls;

/// <summary>The selectable text a selection came from.</summary>
public interface ITextSelectionSource
{
  /// <summary>Selects the whole text. The new selection opens the menu again.</summary>
  void SelectAll();
}
