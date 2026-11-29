namespace CodeSoupCafe.Maui.Controls;

/// <summary>A text selection. SelectionStart indexes the rendered text, never the Markdown source; it is below zero when the platform could not place the selection. Context is the label's binding context, such as the message it shows.</summary>
public sealed record TextSelection(string SelectedText, int SelectionStart, ITextSelectionSource? Source = null, object? Context = null)
{
  /// <summary>The text from the selection start to the end. The source reads it only now; with no source or no known start, the selection is all the text there is.</summary>
  public string TextFromSelectionStart() =>
    Source is { } source && SelectionStart >= 0 ? source.TextFrom(SelectionStart) : SelectedText;
}
