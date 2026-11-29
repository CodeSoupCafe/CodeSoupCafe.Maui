namespace CodeSoupCafe.Maui.Controls;

/// <summary>A text selection. The texts index the rendered text, never the Markdown source. Context is the label's binding context, such as the message it shows.</summary>
public sealed record TextSelection(string TextFromSelectionStart, string SelectedText, ITextSelectionSource? Source = null, object? Context = null);
