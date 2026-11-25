namespace CodeSoupCafe.Maui.Controls;

using System.Globalization;

/// <summary>A caption, a progress bar, and an optional percent text. Progress is 0 to 1.</summary>
public class ProgressBarView : VerticalStackLayout
{
  public const string StyleKey = "CscProgressBarStyle";
  public const string PercentFormat = "{0:P0}";
  public const double LineSpacing = 8;

  public static readonly BindableProperty LabelProperty = BindableProperty.Create(
    nameof(Label),
    typeof(string),
    typeof(ProgressBarView),
    propertyChanged: (bindable, _, _) => ((ProgressBarView)bindable).ApplyLabel());

  public static readonly BindableProperty ProgressProperty = BindableProperty.Create(
    nameof(Progress),
    typeof(double),
    typeof(ProgressBarView),
    0.0,
    propertyChanged: (bindable, _, _) => ((ProgressBarView)bindable).ApplyProgress());

  public static readonly BindableProperty IsPercentShownProperty = BindableProperty.Create(
    nameof(IsPercentShown),
    typeof(bool),
    typeof(ProgressBarView),
    false,
    propertyChanged: (bindable, _, _) => ((ProgressBarView)bindable).ApplyPercentShown());

  public static readonly BindableProperty ProgressColorProperty = BindableProperty.Create(
    nameof(ProgressColor),
    typeof(Color),
    typeof(ProgressBarView),
    propertyChanged: (bindable, _, value) => ((ProgressBarView)bindable).ApplyProgressColor((Color?)value));

  /// <summary>The bar height. -1 (the default) keeps the platform height.</summary>
  public static readonly BindableProperty BarHeightProperty = BindableProperty.Create(
    nameof(BarHeight),
    typeof(double),
    typeof(ProgressBarView),
    -1.0,
    propertyChanged: (bindable, _, value) => ((ProgressBarView)bindable).Control.HeightRequest = (double)value);

  public ProgressBarView()
  {
    this.SetDynamicResource(StyleProperty, StyleKey);
    Caption.IsVisible = false;
    PercentLabel.IsVisible = false;
    PercentLabel.VerticalOptions = LayoutOptions.Center;
    Control.VerticalOptions = LayoutOptions.Center;
    line.ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)];
    line.Add(Control, 0);
    line.Add(PercentLabel, 1);
    Children.Add(Caption);
    Children.Add(line);
    ApplyProgress();
  }

  private readonly Grid line = [];

  public Label Caption { get; } = new();

  public Label PercentLabel { get; } = new();

  public ProgressBar Control { get; } = new();

  public string? Label
  {
    get => (string?)GetValue(LabelProperty);
    set => SetValue(LabelProperty, value);
  }

  /// <summary>0 to 1. Values outside the range are clamped.</summary>
  public double Progress
  {
    get => (double)GetValue(ProgressProperty);
    set => SetValue(ProgressProperty, value);
  }

  public bool IsPercentShown
  {
    get => (bool)GetValue(IsPercentShownProperty);
    set => SetValue(IsPercentShownProperty, value);
  }

  public Color? ProgressColor
  {
    get => (Color?)GetValue(ProgressColorProperty);
    set => SetValue(ProgressColorProperty, value);
  }

  public double BarHeight
  {
    get => (double)GetValue(BarHeightProperty);
    set => SetValue(BarHeightProperty, value);
  }

  // A null color leaves the inner bar to the app's implicit ProgressBar style.
  private void ApplyProgressColor(Color? color)
  {
    if (color is null)
    {
      Control.ClearValue(ProgressBar.ProgressColorProperty);
    }
    else
    {
      Control.ProgressColor = color;
    }
  }

  // The spacing comes only with the percent, so a set width all goes to the bar.
  private void ApplyPercentShown()
  {
    PercentLabel.IsVisible = IsPercentShown;
    line.ColumnSpacing = IsPercentShown ? LineSpacing : 0;
  }

  private void ApplyLabel()
  {
    Caption.Text = Label;
    Caption.IsVisible = !string.IsNullOrEmpty(Label);
    SemanticProperties.SetDescription(Control, Label);
  }

  private void ApplyProgress()
  {
    var progress = Math.Clamp(Progress, 0, 1);
    Control.Progress = progress;
    PercentLabel.Text = string.Format(CultureInfo.CurrentCulture, PercentFormat, progress);
  }
}
