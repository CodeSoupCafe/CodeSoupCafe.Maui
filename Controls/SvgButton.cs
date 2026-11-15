namespace CodeSoupCafe.Maui.Controls;

using System.Windows.Input;
using Microsoft.Extensions.Logging;

/// <summary>An SvgIcon with a command and a press animation. Same API as the free-friend SvgButton.</summary>
public class SvgButton : Border
{
  public static readonly BindableProperty SourceProperty = BindableProperty.Create(
    nameof(Source),
    typeof(string),
    typeof(SvgButton),
    propertyChanged: (bindable, _, value) => ((SvgButton)bindable).icon.Source = (string?)value);

  public static readonly BindableProperty TintColorProperty = BindableProperty.Create(
    nameof(TintColor),
    typeof(Color),
    typeof(SvgButton),
    propertyChanged: (bindable, _, value) => ((SvgButton)bindable).icon.TintColor = (Color?)value);

  public static readonly BindableProperty IconSizeProperty = BindableProperty.Create(
    nameof(IconSize),
    typeof(double),
    typeof(SvgButton),
    24.0,
    propertyChanged: (bindable, _, value) => ((SvgButton)bindable).icon.IconSize = (double)value);

  public static readonly BindableProperty CommandProperty = BindableProperty.Create(
    nameof(Command),
    typeof(ICommand),
    typeof(SvgButton));

  public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(
    nameof(CommandParameter),
    typeof(object),
    typeof(SvgButton));

  public static readonly BindableProperty PressedOpacityProperty = BindableProperty.Create(
    nameof(PressedOpacity),
    typeof(double),
    typeof(SvgButton),
    0.5);

  private readonly SvgIcon icon;

  public SvgButton()
  {
    icon = new SvgIcon
    {
      HorizontalOptions = LayoutOptions.Center,
      VerticalOptions = LayoutOptions.Center,
      InputTransparent = true,
    };

    var tapGesture = new TapGestureRecognizer();
    tapGesture.Tapped += OnTapped;
    GestureRecognizers.Add(tapGesture);

    Content = icon;
    Padding = 0;
    StrokeThickness = 0;
    BackgroundColor = Colors.Transparent;
  }

  public event EventHandler? Clicked;

  public string? Source
  {
    get => (string?)GetValue(SourceProperty);
    set => SetValue(SourceProperty, value);
  }

  public Color? TintColor
  {
    get => (Color?)GetValue(TintColorProperty);
    set => SetValue(TintColorProperty, value);
  }

  public double IconSize
  {
    get => (double)GetValue(IconSizeProperty);
    set => SetValue(IconSizeProperty, value);
  }

  public ICommand? Command
  {
    get => (ICommand?)GetValue(CommandProperty);
    set => SetValue(CommandProperty, value);
  }

  public object? CommandParameter
  {
    get => GetValue(CommandParameterProperty);
    set => SetValue(CommandParameterProperty, value);
  }

  public double PressedOpacity
  {
    get => (double)GetValue(PressedOpacityProperty);
    set => SetValue(PressedOpacityProperty, value);
  }

  /// <summary>The command a tap runs. A subclass picks another from its state.</summary>
  protected virtual ICommand? CommandForTap => Command;

  /// <summary>The icon. A subclass can put it in a larger content row.</summary>
  protected SvgIcon Icon => icon;

  private async void OnTapped(object? sender, TappedEventArgs e) => await PressAsync();

  // The press shows first, then the command runs and Clicked is raised. Every failure is caught and logged.
  internal async Task PressAsync()
  {
    try
    {
      await AnimatePressAsync();
      if (CommandForTap is { } command && command.CanExecute(CommandParameter))
      {
        command.Execute(CommandParameter);
      }

      Clicked?.Invoke(this, EventArgs.Empty);
    }
    catch (Exception exception)
    {
      IPlatformApplication.Current?.Services?.GetService<ILogger<SvgButton>>()
        ?.LogError(exception, "[SvgButton] Tap failed for {Source}", Source);
    }
  }

  // The whole content presses, so a subclass's title dims and scales with the icon.
  private async Task AnimatePressAsync()
  {
    var pressed = Content ?? icon;
    pressed.Opacity = PressedOpacity;
    try
    {
      await pressed.ScaleToAsync(0.92, 60, Easing.CubicOut);
      await pressed.ScaleToAsync(1.0, 80, Easing.CubicIn);
    }
    finally
    {
      pressed.Opacity = 1.0;
    }
  }
}
