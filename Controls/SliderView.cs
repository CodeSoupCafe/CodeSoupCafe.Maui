namespace CodeSoupCafe.Maui.Controls;

/// <summary>A captioned slider. With Steps, the value snaps to the divisions. The default range is 0 to 1, so a unit slider needs no setup.</summary>
public class SliderView : VerticalStackLayout
{
  public const string StyleKey = "CscSliderStyle";

  public static readonly BindableProperty LabelProperty = BindableProperty.Create(
    nameof(Label),
    typeof(string),
    typeof(SliderView),
    propertyChanged: (bindable, _, _) => ((SliderView)bindable).ApplyLabel());

  /// <summary>The screen reader description of the inner slider. Set this, not SemanticProperties.Description, which lands on the layout.</summary>
  public static readonly BindableProperty DescriptionProperty = BindableProperty.Create(
    nameof(Description),
    typeof(string),
    typeof(SliderView),
    propertyChanged: (bindable, _, value) => SemanticProperties.SetDescription(((SliderView)bindable).Control, (string?)value));

  public static readonly BindableProperty MinimumProperty = BindableProperty.Create(
    nameof(Minimum),
    typeof(double),
    typeof(SliderView),
    0.0,
    propertyChanged: (bindable, _, _) => ((SliderView)bindable).ApplyRange());

  public static readonly BindableProperty MaximumProperty = BindableProperty.Create(
    nameof(Maximum),
    typeof(double),
    typeof(SliderView),
    1.0,
    propertyChanged: (bindable, _, _) => ((SliderView)bindable).ApplyRange());

  /// <summary>The number of equal divisions between Minimum and Maximum. Zero means a continuous slider.</summary>
  public static readonly BindableProperty StepsProperty = BindableProperty.Create(
    nameof(Steps),
    typeof(double),
    typeof(SliderView),
    0.0,
    propertyChanged: (bindable, _, _) => ((SliderView)bindable).ApplyRange());

  // Coerced like the stock slider, so a value from the binding source is never written back clamped.
  public static readonly BindableProperty ValueProperty = BindableProperty.Create(
    nameof(Value),
    typeof(double),
    typeof(SliderView),
    0.0,
    BindingMode.TwoWay,
    propertyChanged: (bindable, _, _) => ((SliderView)bindable).ApplyValue(),
    coerceValue: (bindable, value) => ((SliderView)bindable).Fit((double)value));

  public static readonly BindableProperty ThumbColorProperty = BindableProperty.Create(
    nameof(ThumbColor),
    typeof(Color),
    typeof(SliderView),
    propertyChanged: (bindable, _, _) => ((SliderView)bindable).ApplyColors());

  /// <summary>The track from the minimum to the thumb.</summary>
  public static readonly BindableProperty TrackColorProperty = BindableProperty.Create(
    nameof(TrackColor),
    typeof(Color),
    typeof(SliderView),
    propertyChanged: (bindable, _, _) => ((SliderView)bindable).ApplyColors());

  /// <summary>The track from the thumb to the maximum.</summary>
  public static readonly BindableProperty MaximumTrackColorProperty = BindableProperty.Create(
    nameof(MaximumTrackColor),
    typeof(Color),
    typeof(SliderView),
    propertyChanged: (bindable, _, _) => ((SliderView)bindable).ApplyColors());

  /// <summary>The thumb and both tracks while the slider or a parent is disabled. Null leaves the disabled look to the inner slider's style.</summary>
  public static readonly BindableProperty DisabledColorProperty = BindableProperty.Create(
    nameof(DisabledColor),
    typeof(Color),
    typeof(SliderView),
    propertyChanged: (bindable, _, _) => ((SliderView)bindable).ApplyColors());

  private double? stepSize;

  public SliderView()
  {
    this.SetDynamicResource(StyleProperty, StyleKey);
    Caption.IsVisible = false;
    Children.Add(Caption);
    Children.Add(Control);
    Control.ValueChanged += OnControlValueChanged;
    Control.DragStarted += (_, _) => IsDragging = true;
    Control.DragCompleted += (_, _) =>
    {
      IsDragging = false;
      DragCompleted?.Invoke(this, EventArgs.Empty);
    };
  }

  /// <summary>Raised after a snap, with the value before and after. Programmatic sets raise it too, as on the stock slider.</summary>
  public event EventHandler<ValueChangedEventArgs>? ValueChanged;

  /// <summary>Raised when the user lifts the thumb.</summary>
  public event EventHandler? DragCompleted;

  public Label Caption { get; } = new();

  public Slider Control { get; } = new();

  /// <summary>True between DragStarted and DragCompleted.</summary>
  public bool IsDragging { get; private set; }

  public string? Label
  {
    get => (string?)GetValue(LabelProperty);
    set => SetValue(LabelProperty, value);
  }

  public string? Description
  {
    get => (string?)GetValue(DescriptionProperty);
    set => SetValue(DescriptionProperty, value);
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

  public double Steps
  {
    get => (double)GetValue(StepsProperty);
    set => SetValue(StepsProperty, value);
  }

  public double Value
  {
    get => (double)GetValue(ValueProperty);
    set => SetValue(ValueProperty, value);
  }

  public Color? ThumbColor
  {
    get => (Color?)GetValue(ThumbColorProperty);
    set => SetValue(ThumbColorProperty, value);
  }

  public Color? TrackColor
  {
    get => (Color?)GetValue(TrackColorProperty);
    set => SetValue(TrackColorProperty, value);
  }

  public Color? MaximumTrackColor
  {
    get => (Color?)GetValue(MaximumTrackColorProperty);
    set => SetValue(MaximumTrackColorProperty, value);
  }

  public Color? DisabledColor
  {
    get => (Color?)GetValue(DisabledColorProperty);
    set => SetValue(DisabledColorProperty, value);
  }

  /// <summary>Sets the range in one call. A maximum at or under the minimum becomes minimum + 1.</summary>
  public void SetRange(double minimum, double maximum, double? steps)
  {
    Minimum = minimum;
    Maximum = maximum > minimum ? maximum : minimum + 1;
    Steps = steps is > 0 ? steps.Value : 0;
  }

  public double Snap(double value) =>
    stepSize is { } step ? Control.Minimum + (Math.Round((value - Control.Minimum) / step) * step) : value;

  protected override void OnPropertyChanged(string? propertyName = null)
  {
    base.OnPropertyChanged(propertyName);
    if (propertyName == IsEnabledProperty.PropertyName)
    {
      ApplyColors();
    }
  }

  private double Fit(double value) => Snap(Math.Clamp(value, Control.Minimum, Control.Maximum));

  // IsEnabled is false here also when a parent is disabled.
  private void ApplyColors()
  {
    var disabled = IsEnabled ? null : DisabledColor;
    ApplyColor(Slider.ThumbColorProperty, disabled ?? ThumbColor);
    ApplyColor(Slider.MinimumTrackColorProperty, disabled ?? TrackColor);
    ApplyColor(Slider.MaximumTrackColorProperty, disabled ?? MaximumTrackColor);
  }

  // An unset color leaves the inner slider to the app's implicit Slider style.
  private void ApplyColor(BindableProperty property, Color? color)
  {
    if (color is null)
    {
      Control.ClearValue(property);
    }
    else
    {
      Control.SetValue(property, color);
    }
  }

  private void OnControlValueChanged(object? sender, ValueChangedEventArgs e)
  {
    var snapped = Snap(e.NewValue);
    if (snapped != e.NewValue)
    {
      Control.Value = snapped;
      return;
    }

    Value = snapped;
    ValueChanged?.Invoke(this, new ValueChangedEventArgs(e.OldValue, snapped));
  }

  private void ApplyLabel()
  {
    Caption.Text = Label;
    Caption.IsVisible = !string.IsNullOrEmpty(Label);
  }

  // MAUI rejects a minimum above the maximum, so the order of the two writes depends on the direction.
  private void ApplyRange()
  {
    var minimum = Minimum;
    var maximum = Maximum > minimum ? Maximum : minimum + 1;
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

    stepSize = Steps > 0 ? (maximum - minimum) / Steps : null;

    // A range change refits the value, as the stock slider does.
    Value = Fit(Value);
    ApplyValue();
  }

  private void ApplyValue()
  {
    if (Control.Value != Value)
    {
      Control.Value = Value;
    }
  }
}
