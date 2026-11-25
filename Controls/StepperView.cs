namespace CodeSoupCafe.Maui.Controls;

using System.Globalization;

/// <summary>A caption, the value, and a stepper on one line. With no Label, the value text takes the caption place, so ValueFormat can hold the words.</summary>
public class StepperView : VerticalStackLayout
{
  public const string StyleKey = "CscStepperStyle";
  public const string DefaultValueFormat = "{0:0.##}";
  public const double DefaultMaximumSpan = 100;
  public const double LineSpacing = 8;

  public static readonly BindableProperty LabelProperty = BindableProperty.Create(
    nameof(Label),
    typeof(string),
    typeof(StepperView),
    propertyChanged: (bindable, _, _) => ((StepperView)bindable).ApplyLabel());

  public static readonly BindableProperty MinimumProperty = BindableProperty.Create(
    nameof(Minimum),
    typeof(double),
    typeof(StepperView),
    0.0,
    propertyChanged: (bindable, _, _) => ((StepperView)bindable).ApplyRange());

  public static readonly BindableProperty MaximumProperty = BindableProperty.Create(
    nameof(Maximum),
    typeof(double),
    typeof(StepperView),
    DefaultMaximumSpan,
    propertyChanged: (bindable, _, _) => ((StepperView)bindable).ApplyRange());

  public static readonly BindableProperty IncrementProperty = BindableProperty.Create(
    nameof(Increment),
    typeof(double),
    typeof(StepperView),
    1.0,
    propertyChanged: (bindable, _, value) => ((StepperView)bindable).Control.Increment = (double)value);

  // Coerced like the stock stepper, so a value from the binding source is never written back clamped.
  public static readonly BindableProperty ValueProperty = BindableProperty.Create(
    nameof(Value),
    typeof(double),
    typeof(StepperView),
    0.0,
    BindingMode.TwoWay,
    propertyChanged: (bindable, _, _) => ((StepperView)bindable).ApplyValue(),
    coerceValue: (bindable, value) => ((StepperView)bindable).Fit((double)value));

  public static readonly BindableProperty ValueFormatProperty = BindableProperty.Create(
    nameof(ValueFormat),
    typeof(string),
    typeof(StepperView),
    DefaultValueFormat,
    propertyChanged: (bindable, _, _) => ((StepperView)bindable).ApplyValueText());

  public static readonly BindableProperty IsValueShownProperty = BindableProperty.Create(
    nameof(IsValueShown),
    typeof(bool),
    typeof(StepperView),
    true,
    propertyChanged: (bindable, _, value) => ((StepperView)bindable).ValueLabel.IsVisible = (bool)value);

  /// <summary>The caption and value text size. Unset leaves the labels to the app's Label style.</summary>
  public static readonly BindableProperty FontSizeProperty = BindableProperty.Create(
    nameof(FontSize),
    typeof(double),
    typeof(StepperView),
    -1.0,
    propertyChanged: (bindable, _, _) => ((StepperView)bindable).ApplyText());

  public static readonly BindableProperty FontAttributesProperty = BindableProperty.Create(
    nameof(FontAttributes),
    typeof(FontAttributes),
    typeof(StepperView),
    FontAttributes.None,
    propertyChanged: (bindable, _, _) => ((StepperView)bindable).ApplyText());

  /// <summary>The caption and value text color. Null leaves the labels to the app's Label style.</summary>
  public static readonly BindableProperty TextColorProperty = BindableProperty.Create(
    nameof(TextColor),
    typeof(Color),
    typeof(StepperView),
    propertyChanged: (bindable, _, _) => ((StepperView)bindable).ApplyText());

  public StepperView()
  {
    this.SetDynamicResource(StyleProperty, StyleKey);
    Caption.IsVisible = false;
    Caption.VerticalOptions = LayoutOptions.Center;
    ValueLabel.VerticalOptions = LayoutOptions.Center;
    Control.VerticalOptions = LayoutOptions.Center;
    var line = new Grid
    {
      ColumnSpacing = LineSpacing,
      ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto)],
    };
    line.Add(Caption, 0);
    line.Add(ValueLabel, 1);
    line.Add(Control, 2);
    Children.Add(line);
    ApplyLabel();
    ApplyRange();
    Control.ValueChanged += (_, e) =>
    {
      Value = e.NewValue;
      ValueChanged?.Invoke(this, e);
    };
  }

  /// <summary>Raised when the value changes, by a tap or by code.</summary>
  public event EventHandler<ValueChangedEventArgs>? ValueChanged;

  public Label Caption { get; } = new RowLabel();

  public Label ValueLabel { get; } = new RowLabel();

  public Stepper Control { get; } = new();

  public string? Label
  {
    get => (string?)GetValue(LabelProperty);
    set => SetValue(LabelProperty, value);
  }

  public double Minimum
  {
    get => (double)GetValue(MinimumProperty);
    set => SetValue(MinimumProperty, value);
  }

  public double Maximum
  {
    get => (double)GetValue(MaximumProperty);
    set => SetValue(MaximumProperty, value);
  }

  public double Increment
  {
    get => (double)GetValue(IncrementProperty);
    set => SetValue(IncrementProperty, value);
  }

  public double Value
  {
    get => (double)GetValue(ValueProperty);
    set => SetValue(ValueProperty, value);
  }

  /// <summary>A composite format string for the value text, with the value as {0}.</summary>
  public string ValueFormat
  {
    get => (string)GetValue(ValueFormatProperty);
    set => SetValue(ValueFormatProperty, value);
  }

  public bool IsValueShown
  {
    get => (bool)GetValue(IsValueShownProperty);
    set => SetValue(IsValueShownProperty, value);
  }

  public double FontSize
  {
    get => (double)GetValue(FontSizeProperty);
    set => SetValue(FontSizeProperty, value);
  }

  public FontAttributes FontAttributes
  {
    get => (FontAttributes)GetValue(FontAttributesProperty);
    set => SetValue(FontAttributesProperty, value);
  }

  public Color? TextColor
  {
    get => (Color?)GetValue(TextColorProperty);
    set => SetValue(TextColorProperty, value);
  }

  // The row text keeps its look while the stepper is disabled, as a label beside a stock stepper does.
  private sealed class RowLabel : Label
  {
    protected override bool IsEnabledCore => true;
  }

  private double Fit(double value) => Math.Clamp(value, Control.Minimum, Control.Maximum);

  // With no caption, the value text spans the caption column, so the row reads as one label and the stepper.
  private void ApplyLabel()
  {
    var hasCaption = !string.IsNullOrEmpty(Label);
    Caption.Text = Label;
    Caption.IsVisible = hasCaption;
    Grid.SetColumn(ValueLabel, hasCaption ? 1 : 0);
    Grid.SetColumnSpan(ValueLabel, hasCaption ? 1 : 2);
    ApplyDescription();
  }

  private void ApplyDescription() => SemanticProperties.SetDescription(Control, string.IsNullOrEmpty(Label) ? ValueLabel.Text : Label);

  // Only a text property the owner set reaches the labels; the rest stay with the app's Label style.
  private void ApplyText()
  {
    foreach (var label in new[] { Caption, ValueLabel })
    {
      CopyOrClear(label, FontSizeProperty, Microsoft.Maui.Controls.Label.FontSizeProperty, FontSize);
      CopyOrClear(label, FontAttributesProperty, Microsoft.Maui.Controls.Label.FontAttributesProperty, FontAttributes);
      CopyOrClear(label, TextColorProperty, Microsoft.Maui.Controls.Label.TextColorProperty, TextColor);
    }
  }

  private void CopyOrClear(Label label, BindableProperty own, BindableProperty target, object? value)
  {
    if (IsSet(own) && value is not null)
    {
      label.SetValue(target, value);
    }
    else
    {
      label.ClearValue(target);
    }
  }

  // MAUI rejects a minimum above the maximum, so the order of the two writes depends on the direction.
  private void ApplyRange()
  {
    var minimum = Minimum;
    var maximum = Maximum > minimum ? Maximum : minimum + Math.Max(Increment, double.Epsilon);
    if (minimum >= Control.Maximum)
    {
      Control.Maximum = maximum;
      Control.Minimum = minimum;
    }
    else
    {
      Control.Minimum = minimum;
      Control.Maximum = maximum;
    }

    // A range change refits the value, as the stock stepper does.
    Value = Fit(Value);
    ApplyValue();
  }

  private void ApplyValue()
  {
    if (Control.Value != Value)
    {
      Control.Value = Value;
    }

    ApplyValueText();
  }

  private void ApplyValueText()
  {
    ValueLabel.Text = string.Format(CultureInfo.CurrentCulture, ValueFormat, Value);
    ApplyDescription();
  }
}
