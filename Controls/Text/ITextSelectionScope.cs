namespace CodeSoupCafe.Maui.Controls;

/// <summary>A document shown as several labels, one row each. The binding context of a row's label implements it, so Read from here goes on past the row and Select all acts on the whole document. The text is built only when a row asks for it.</summary>
public interface ITextSelectionScope
{
  /// <summary>The rendered text of every row after this one, rows joined by a blank line. Empty for the last row.</summary>
  string TextAfterRow();

  /// <summary>The rendered text of the whole document, rows joined by a blank line.</summary>
  string WholeText();
}
