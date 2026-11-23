namespace CodeSoupCafe.Maui.Controls;

public sealed class ActionMenuClosedEventArgs(object? context, NavigationLink? ranItem = null) : EventArgs
{
  public object? Context { get; } = context;

  /// <summary>The row whose tap closed the menu. Null when the menu closed for another reason.</summary>
  public NavigationLink? RanItem { get; } = ranItem;
}

/// <summary>The backdrop tap that is about to close the menu, in the parent grid's units.</summary>
public sealed class ActionMenuBackdropTappedEventArgs(Point positionInRoot) : EventArgs
{
  public Point PositionInRoot { get; } = positionInRoot;
}
