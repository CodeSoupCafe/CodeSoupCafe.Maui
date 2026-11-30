namespace CodeSoupCafe.Maui.Controls;

/// <summary>A text selection. SelectionStart indexes the rendered text, never the Markdown source; it is below zero when the platform could not place the selection. Context is the label's binding context, such as the message it shows. IsWholeSource is true when the selection covers the label's whole text.</summary>
public sealed record TextSelection(string SelectedText, int SelectionStart, ITextSelectionSource? Source = null, object? Context = null, bool IsWholeSource = false)
{
  /// <summary>The blank line between two rows of a document in the joined text.</summary>
  public const string RowSeparator = "\n\n";

  /// <summary>The text from the selection start to the end of the document. The source reads its part only now; a row in an <see cref="ITextSelectionScope"/> goes on with the rows after it. With no source or no known start, the selection is all the text there is.</summary>
  public string TextFromSelectionStart()
  {
    var fromStart = Source is { } source && SelectionStart >= 0 ? source.TextFrom(SelectionStart) : SelectedText;
    return Context is ITextSelectionScope scope ? Join(fromStart, scope.TextAfterRow()) : fromStart;
  }

  /// <summary>The selected text, or the whole document when the whole row is selected inside an <see cref="ITextSelectionScope"/>: Select all acts on the document.</summary>
  public string SelectedTextInScope() =>
    IsWholeSource && Context is ITextSelectionScope scope ? scope.WholeText() : SelectedText;

  private static string Join(string first, string second) =>
    second.Length == 0 ? first : first.Length == 0 ? second : first + RowSeparator + second;
}
