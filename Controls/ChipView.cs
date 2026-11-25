namespace CodeSoupCafe.Maui.Controls;

using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;

/// <summary>A small rounded chip with text and an optional SVG icon. The owner sets IsSelected; a tap raises Tapped and runs Command. One control covers filter, option, and inline chips by its properties.</summary>
public class ChipView : Border
{
  public const string StyleKey = "CscChipStyle";
  public const string CompactStyleKey = "CscChipCompactStyle";
  public const string OutlineStyleKey = "CscChipOutlineStyle";
  public const string ClearStyleKey = "CscChipClearStyle";
  public const double DefaultCornerRadius = 16;
  public const double DefaultFontSize = 13;
  public const double DefaultIconSize = 16;
  public const double DefaultIconSpacing = 6;

  public static readonly BindableProperty TextProperty = BindableProperty.Create(
    nameof(Text),
    typeof(string),
    typeof(ChipView),
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyText());

  public static readonly BindableProperty IconSpacingProperty = BindableProperty.Create(
    nameof(IconSpacing),
    typeof(double),
    typeof(ChipView),
    DefaultIconSpacing,
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyIconOrder());

  public static readonly BindableProperty IsIconAfterTextProperty = BindableProperty.Create(
    nameof(IsIconAfterText),
    typeof(bool),
    typeof(ChipView),
    false,
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyIconOrder());

  public static readonly BindableProperty IconSourceProperty = BindableProperty.Create(
    nameof(IconSource),
    typeof(string),
    typeof(ChipView),
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyIcon());

  public static readonly BindableProperty IsSelectedProperty = BindableProperty.Create(
    nameof(IsSelected),
    typeof(bool),
    typeof(ChipView),
    false,
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyColors());

  public static readonly BindableProperty CommandProperty = BindableProperty.Create(
    nameof(Command),
    typeof(ICommand),
    typeof(ChipView),
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyTapTarget());

  public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(nameof(CommandParameter), typeof(object), typeof(ChipView));

  public static readonly BindableProperty FillColorProperty = BindableProperty.Create(
    nameof(FillColor),
    typeof(Color),
    typeof(ChipView),
    Colors.Transparent,
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyColors());

  public static readonly BindableProperty SelectedFillColorProperty = BindableProperty.Create(
    nameof(SelectedFillColor),
    typeof(Color),
    typeof(ChipView),
    Colors.Transparent,
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyColors());

  public static readonly BindableProperty StrokeBrushProperty = BindableProperty.Create(
    nameof(StrokeBrush),
    typeof(Brush),
    typeof(ChipView),
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyColors());

  public static readonly BindableProperty SelectedStrokeBrushProperty = BindableProperty.Create(
    nameof(SelectedStrokeBrush),
    typeof(Brush),
    typeof(ChipView),
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyColors());

  public static readonly BindableProperty TextColorProperty = BindableProperty.Create(
    nameof(TextColor),
    typeof(Color),
    typeof(ChipView),
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyColors());

  public static readonly BindableProperty SelectedTextColorProperty = BindableProperty.Create(
    nameof(SelectedTextColor),
    typeof(Color),
    typeof(ChipView),
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyColors());

  public static readonly BindableProperty CornerRadiusProperty = BindableProperty.Create(
    nameof(CornerRadius),
    typeof(double),
    typeof(ChipView),
    DefaultCornerRadius,
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyShape());

  public static readonly BindableProperty FontSizeProperty = BindableProperty.Create(
    nameof(FontSize),
    typeof(double),
    typeof(ChipView),
    DefaultFontSize,
    propertyChanged: (bindable, _, value) => ((ChipView)bindable).label.FontSize = (double)value);

  public static readonly BindableProperty IconSizeProperty = BindableProperty.Create(
    nameof(IconSize),
    typeof(double),
    typeof(ChipView),
    DefaultIconSize,
    propertyChanged: (bindable, _, value) => ((ChipView)bindable).icon.IconSize = (double)value);

  public static readonly BindableProperty SelectedStrokeThicknessProperty = BindableProperty.Create(
    nameof(SelectedStrokeThickness),
    typeof(double),
    typeof(ChipView),
    double.NaN,
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyColors());

  public static readonly BindableProperty IconColorProperty = BindableProperty.Create(
    nameof(IconColor),
    typeof(Color),
    typeof(ChipView),
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyColors());

  public static readonly BindableProperty IconCommandProperty = BindableProperty.Create(
    nameof(IconCommand),
    typeof(ICommand),
    typeof(ChipView),
    propertyChanged: (bindable, _, _) => ((ChipView)bindable).ApplyIconTarget());

  public static readonly BindableProperty IconCommandParameterProperty = BindableProperty.Create(nameof(IconCommandParameter), typeof(object), typeof(ChipView));

  public static readonly BindableProperty IconDescriptionProperty = BindableProperty.Create(
    nameof(IconDescription),
    typeof(string),
    typeof(ChipView),
    propertyChanged: (bindable, _, value) => SemanticProperties.SetDescription(((ChipView)bindable).iconHost, (string?)value));

  public static readonly Thickness IconTargetPadding = new(6, 4);

  private readonly Label label = new() { FontSize = DefaultFontSize, VerticalOptions = LayoutOptions.Center };
  private readonly SvgIcon icon = new() { IconSize = DefaultIconSize, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
  private readonly ContentView iconHost = new() { IsVisible = false, VerticalOptions = LayoutOptions.Center };
  private readonly Grid row = new() { InputTransparent = true };
  private readonly TapGestureRecognizer iconTap = new();
  private readonly TapGestureRecognizer chipTap = new();
  private EventHandler? tapped;
  private double normalStrokeThickness;
  private bool applyingStroke;
  private bool textIsDescription;
  private bool writingDescription;

  public ChipView()
  {
    normalStrokeThickness = StrokeThickness;
    iconHost.Content = icon;
    row.Children.Add(iconHost);
    row.Children.Add(label);
    ApplyIconOrder();
    Content = row;
    chipTap.Tapped += (_, _) => Tap();
    iconTap.Tapped += (_, _) => TapIcon();
    ApplyShape();
    ApplyColors();
    // Last, so a style that applies at once finds every part built.
    this.SetDynamicResource(StyleProperty, StyleKey);
  }

  /// <summary>Raised on a tap, before Command runs. A chip with no handler and no Command takes no tap, so a tap reaches its parent.</summary>
  public event EventHandler? Tapped
  {
    add
    {
      tapped += value;
      ApplyTapTarget();
    }
    remove
    {
      tapped -= value;
      ApplyTapTarget();
    }
  }

  /// <summary>True while a tap on the chip does something (a Command or a Tapped handler).</summary>
  public bool IsTapTarget => GestureRecognizers.Contains(chipTap);

  public string? Text
  {
    get => (string?)GetValue(TextProperty);
    set => SetValue(TextProperty, value);
  }

  /// <summary>SVG markup or a library icon source. Null shows no icon.</summary>
  public string? IconSource
  {
    get => (string?)GetValue(IconSourceProperty);
    set => SetValue(IconSourceProperty, value);
  }

  /// <summary>The owner sets it from its state. A tap does not set it.</summary>
  public bool IsSelected
  {
    get => (bool)GetValue(IsSelectedProperty);
    set => SetValue(IsSelectedProperty, value);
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

  public Color FillColor
  {
    get => (Color)GetValue(FillColorProperty);
    set => SetValue(FillColorProperty, value);
  }

  public Color SelectedFillColor
  {
    get => (Color)GetValue(SelectedFillColorProperty);
    set => SetValue(SelectedFillColorProperty, value);
  }

  public Brush? StrokeBrush
  {
    get => (Brush?)GetValue(StrokeBrushProperty);
    set => SetValue(StrokeBrushProperty, value);
  }

  public Brush? SelectedStrokeBrush
  {
    get => (Brush?)GetValue(SelectedStrokeBrushProperty);
    set => SetValue(SelectedStrokeBrushProperty, value);
  }

  public Color? TextColor
  {
    get => (Color?)GetValue(TextColorProperty);
    set => SetValue(TextColorProperty, value);
  }

  public Color? SelectedTextColor
  {
    get => (Color?)GetValue(SelectedTextColorProperty);
    set => SetValue(SelectedTextColorProperty, value);
  }

  public double CornerRadius
  {
    get => (double)GetValue(CornerRadiusProperty);
    set => SetValue(CornerRadiusProperty, value);
  }

  public double FontSize
  {
    get => (double)GetValue(FontSizeProperty);
    set => SetValue(FontSizeProperty, value);
  }

  public double IconSize
  {
    get => (double)GetValue(IconSizeProperty);
    set => SetValue(IconSizeProperty, value);
  }

  /// <summary>The space between the icon and the text.</summary>
  public double IconSpacing
  {
    get => (double)GetValue(IconSpacingProperty);
    set => SetValue(IconSpacingProperty, value);
  }

  /// <summary>True puts the icon after the text, as a trailing mark.</summary>
  public bool IsIconAfterText
  {
    get => (bool)GetValue(IsIconAfterTextProperty);
    set => SetValue(IsIconAfterTextProperty, value);
  }

  /// <summary>The stroke thickness while selected. NaN keeps StrokeThickness.</summary>
  public double SelectedStrokeThickness
  {
    get => (double)GetValue(SelectedStrokeThicknessProperty);
    set => SetValue(SelectedStrokeThicknessProperty, value);
  }

  /// <summary>The icon tint. Null uses the text color.</summary>
  public Color? IconColor
  {
    get => (Color?)GetValue(IconColorProperty);
    set => SetValue(IconColorProperty, value);
  }

  /// <summary>When set, the icon is its own tap target (for example a remove mark) and a tap on it does not tap the chip.</summary>
  public ICommand? IconCommand
  {
    get => (ICommand?)GetValue(IconCommandProperty);
    set => SetValue(IconCommandProperty, value);
  }

  public object? IconCommandParameter
  {
    get => GetValue(IconCommandParameterProperty);
    set => SetValue(IconCommandParameterProperty, value);
  }

  /// <summary>The screen reader text of the icon tap target.</summary>
  public string? IconDescription
  {
    get => (string?)GetValue(IconDescriptionProperty);
    set => SetValue(IconDescriptionProperty, value);
  }

  /// <summary>The text label, for tests and for an owner that binds more than the text.</summary>
  public Label Label => label;

  /// <summary>The icon view. It shows only while IconSource is set.</summary>
  public SvgIcon Icon => icon;

  /// <summary>The view around the icon. It takes the icon taps while IconCommand is set.</summary>
  public ContentView IconTarget => iconHost;

  /// <summary>Runs the tap: raises Tapped, then the command. The gesture calls it; code and tests can too.</summary>
  public void Tap()
  {
    tapped?.Invoke(this, EventArgs.Empty);
    if (Command?.CanExecute(CommandParameter) == true)
    {
      Command.Execute(CommandParameter);
    }
  }

  /// <summary>Runs the icon tap: the icon command only. The icon gesture calls it; code and tests can too.</summary>
  public void TapIcon()
  {
    if (IconCommand?.CanExecute(IconCommandParameter) == true)
    {
      IconCommand.Execute(IconCommandParameter);
    }
  }

  protected override void OnPropertyChanged(string? propertyName = null)
  {
    base.OnPropertyChanged(propertyName);
    if (propertyName == StrokeThicknessProperty.PropertyName && !applyingStroke)
    {
      normalStrokeThickness = StrokeThickness;
      ApplyColors();
    }
    else if (propertyName == SemanticProperties.DescriptionProperty.PropertyName && !writingDescription)
    {
      textIsDescription = false;
    }
  }

  // The text is the screen reader description until the owner sets its own.
  private void ApplyText()
  {
    label.Text = Text;
    if (textIsDescription || !IsSet(SemanticProperties.DescriptionProperty))
    {
      writingDescription = true;
      SemanticProperties.SetDescription(this, Text);
      writingDescription = false;
      textIsDescription = true;
    }
  }

  private void ApplyTapTarget()
  {
    var interactive = Command is not null || tapped is not null;
    if (interactive && !GestureRecognizers.Contains(chipTap))
    {
      GestureRecognizers.Add(chipTap);
    }
    else if (!interactive)
    {
      GestureRecognizers.Remove(chipTap);
    }
  }

  // A Grid, not a stack, so the text wraps when the parent limits the width; the gap shows only with an icon.
  private void ApplyIconOrder()
  {
    var iconColumn = IsIconAfterText ? 1 : 0;
    row.ColumnDefinitions.Clear();
    row.ColumnDefinitions.Add(new ColumnDefinition(IsIconAfterText ? GridLength.Star : GridLength.Auto));
    row.ColumnDefinitions.Add(new ColumnDefinition(IsIconAfterText ? GridLength.Auto : GridLength.Star));
    Grid.SetColumn(iconHost, iconColumn);
    Grid.SetColumn(label, 1 - iconColumn);
    row.ColumnSpacing = iconHost.IsVisible ? IconSpacing : 0;
  }

  private void ApplyIcon()
  {
    icon.Source = IconSource;
    iconHost.IsVisible = !string.IsNullOrEmpty(IconSource);
    ApplyIconOrder();
  }

  private void ApplyIconTarget()
  {
    var interactive = IconCommand is not null;
    row.InputTransparent = !interactive;
    iconHost.Padding = interactive ? IconTargetPadding : default;
    iconHost.Margin = interactive ? new Thickness(-IconTargetPadding.Left, -IconTargetPadding.Top, -IconTargetPadding.Right, -IconTargetPadding.Bottom) : default;
    label.InputTransparent = interactive;
    if (interactive && !iconHost.GestureRecognizers.Contains(iconTap))
    {
      iconHost.GestureRecognizers.Add(iconTap);
    }
    else if (!interactive)
    {
      iconHost.GestureRecognizers.Remove(iconTap);
    }
  }

  private void ApplyShape() => StrokeShape = new RoundRectangle { CornerRadius = CornerRadius };

  private void ApplyColors()
  {
    BackgroundColor = IsSelected ? SelectedFillColor : FillColor;
    Stroke = IsSelected ? SelectedStrokeBrush : StrokeBrush;
    // A local write: with SelectedStrokeThickness set, StrokeThickness is the chip's own value, not a binding.
    var thickness = IsSelected && !double.IsNaN(SelectedStrokeThickness) ? SelectedStrokeThickness : normalStrokeThickness;
    if (StrokeThickness != thickness)
    {
      applyingStroke = true;
      StrokeThickness = thickness;
      applyingStroke = false;
    }

    var textColor = IsSelected ? SelectedTextColor ?? TextColor : TextColor;
    if (textColor is not null)
    {
      label.TextColor = textColor;
    }

    var iconColor = IconColor ?? textColor;
    if (iconColor is not null)
    {
      icon.TintColor = iconColor;
    }
  }
}
