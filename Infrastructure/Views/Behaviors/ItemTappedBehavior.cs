namespace CodeSoupCafe.Maui.Infrastructure.Views.Behaviors
{
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;
  using System.Windows.Input;

  /// <summary>
  /// ListView Item Tapped Behavior.
  /// </summary>
  public class ItemTappedBehavior : Behavior<ListView>
  {
    /// <summary>
    /// Gets or sets the command.
    /// </summary>
    /// <value>The command.</value>
    public ICommand Command { get; set; }

    /// <inheritDoc />
    protected override void OnAttachedTo(ListView bindable)
    {
      base.OnAttachedTo(bindable);
      bindable.ItemTapped += OnItemTapped;
    }

    /// <inheritDoc />
    protected override void OnDetachingFrom(ListView bindable)
    {
      base.OnDetachingFrom(bindable);
      bindable.ItemTapped -= OnItemTapped;
    }

    private void OnItemTapped(object sender, ItemTappedEventArgs e)
    {
      if (Command == null || e.Item == null) return;

      if (Command.CanExecute(e.Item))
        Command.Execute(e.Item);
    }
  }
}