namespace CodeSoupCafe.Maui.Models;

/// <summary>The first and last visible item indexes of a list.</summary>
public readonly record struct VisibleRange(int FirstIndex, int LastIndex);
