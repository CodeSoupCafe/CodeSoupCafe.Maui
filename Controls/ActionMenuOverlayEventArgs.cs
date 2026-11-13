namespace CodeSoupCafe.Maui.Controls;

public sealed class ActionMenuClosedEventArgs(object? context) : EventArgs
{
  public object? Context { get; } = context;
}

/// <summary>The backdrop tap that is about to close the menu, in the parent grid's units.</summary>
public sealed class ActionMenuBackdropTappedEventArgs(Point positionInRoot) : EventArgs
{
  public Point PositionInRoot { get; } = positionInRoot;
}
