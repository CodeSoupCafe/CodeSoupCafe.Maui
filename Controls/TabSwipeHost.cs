namespace CodeSoupCafe.Maui.Controls;

using System.Windows.Input;

/// <summary>Runs a command on a left or right swipe across its content. Android only (TabSwipeHostHandler, registered by UseCodeSoupCafeMaui). Children keep every touch.</summary>
public class TabSwipeHost : ContentView
{
  public static readonly BindableProperty SwipeLeftCommandProperty =
    BindableProperty.Create(nameof(SwipeLeftCommand), typeof(ICommand), typeof(TabSwipeHost));

  public static readonly BindableProperty SwipeRightCommandProperty =
    BindableProperty.Create(nameof(SwipeRightCommand), typeof(ICommand), typeof(TabSwipeHost));

  public static readonly BindableProperty IsSwipeEnabledProperty =
    BindableProperty.Create(nameof(IsSwipeEnabled), typeof(bool), typeof(TabSwipeHost), true);

  /// <summary>False while a child owns the touch, such as a drag. A touch that saw it false never swipes.</summary>
  public bool IsSwipeEnabled
  {
    get => (bool)GetValue(IsSwipeEnabledProperty);
    set => SetValue(IsSwipeEnabledProperty, value);
  }

  /// <summary>Runs when the finger swipes to the left.</summary>
  public ICommand? SwipeLeftCommand
  {
    get => (ICommand?)GetValue(SwipeLeftCommandProperty);
    set => SetValue(SwipeLeftCommandProperty, value);
  }

  /// <summary>Runs when the finger swipes to the right.</summary>
  public ICommand? SwipeRightCommand
  {
    get => (ICommand?)GetValue(SwipeRightCommandProperty);
    set => SetValue(SwipeRightCommandProperty, value);
  }

  /// <summary>Called by the platform view when the finger lifts. Travel is in device-independent units.</summary>
  public void OnDragEnded(double deltaX, double deltaY)
  {
    var command = TabSwipeGesture.DirectionOf(deltaX, deltaY) switch
    {
      SwipeDirection.Left => SwipeLeftCommand,
      SwipeDirection.Right => SwipeRightCommand,
      _ => null
    };

    if (command?.CanExecute(null) == true)
    {
      command.Execute(null);
    }
  }
}
