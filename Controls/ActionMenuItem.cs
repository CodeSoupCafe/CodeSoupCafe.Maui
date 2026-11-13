namespace CodeSoupCafe.Maui.Controls;

using System.Windows.Input;

/// <summary>One row of an ActionMenuOverlay: an SVG icon, a label, and the command a tap runs.</summary>
public sealed class ActionMenuItem(string iconSource, string label, ICommand command, object? commandParameter = null, string? automationId = null)
{
  public string IconSource { get; } = iconSource;

  public string Label { get; } = label;

  public ICommand Command { get; } = command;

  public object? CommandParameter { get; } = commandParameter;

  public string? AutomationId { get; } = automationId;
}

public sealed class ActionMenuClosedEventArgs(object? context) : EventArgs
{
  public object? Context { get; } = context;
}
