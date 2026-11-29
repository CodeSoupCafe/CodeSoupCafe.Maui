namespace CodeSoupCafe.Maui.Controls;

/// <summary>The app's rows for a text selection. With none registered, a <see cref="SelectableLabel"/> keeps the system selection menu.</summary>
public interface ITextSelectionMenu
{
  IReadOnlyList<NavigationLink> Build(TextSelection selection);

  /// <summary>True when the text stays selected after this row runs.</summary>
  bool KeepsSelection(NavigationLink? ranItem);
}
