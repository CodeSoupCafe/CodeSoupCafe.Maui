namespace CodeSoupCafe.Maui.Controls;

using System.Windows.Input;

/// <summary>An icon button with an on look and an off look. On shows full; off shows faded, like an unpinned card pin. It can show a text title beside the icon.</summary>
public class ToggleIconButton : SvgButton
{
  public const string OnStyleKey = "CscToggleButtonOnStyle";
  public const string OffStyleKey = "CscToggleButtonOffStyle";
  public const double TextSpacing = 6;
  public static readonly Thickness TextPadding = new(9, 0, 12, 0);

  public static readonly BindableProperty IsOnProperty = BindableProperty.Create(
    nameof(IsOn),
    typeof(bool),
    typeof(ToggleIconButton),
    false,
    propertyChanged: (bindable, _, _) => ((ToggleIconButton)bindable).ApplyStyle());

  public static readonly BindableProperty OffCommandProperty = BindableProperty.Create(
    nameof(OffCommand),
    typeof(ICommand),
    typeof(ToggleIconButton));

  public static readonly BindableProperty TextProperty = BindableProperty.Create(
    nameof(Text),
    typeof(string),
    typeof(ToggleIconButton),
    propertyChanged: (bindable, _, value) => ((ToggleIconButton)bindable).OnTextChanged((string?)value));

  public static readonly BindableProperty IsTextShownProperty = BindableProperty.Create(
    nameof(IsTextShown),
    typeof(bool),
    typeof(ToggleIconButton),
    false,
    propertyChanged: (bindable, _, _) => ((ToggleIconButton)bindable).ApplyTextShown());

  public static readonly BindableProperty BadgeCountProperty = BindableProperty.Create(
    nameof(BadgeCount),
    typeof(int),
    typeof(ToggleIconButton),
    0,
    propertyChanged: (bindable, _, value) => ((ToggleIconButton)bindable).badge.Count = (int)value);

  // The badge lies in the top right corner of the button and inside its bounds, so no parent cuts it.
  private readonly CountBadge badge = new();
  private readonly HorizontalStackLayout textRow;
  private readonly Label label;
  private double lastLabelWidth;

  public ToggleIconButton()
  {
    label = new Label
    {
      IsVisible = false,
      FontSize = 14,
      MaxLines = 1,
      LineBreakMode = LineBreakMode.NoWrap,
      VerticalOptions = LayoutOptions.Center,
      InputTransparent = true,
    };
    label.SetBinding(Label.TextColorProperty, new Binding(nameof(TintColor), source: this));
    label.SizeChanged += (_, _) => RememberLabelWidth(label.Width);

    // The icon leaves the base content first, so the row becomes its only parent.
    Content = null;
    textRow = new HorizontalStackLayout
    {
      Spacing = TextSpacing,
      HorizontalOptions = LayoutOptions.Center,
      VerticalOptions = LayoutOptions.Center,
      InputTransparent = true,
      Children = { Icon, label },
    };

    // The content fills the button, so the badge corner is the button corner.
    Content = new Grid { InputTransparent = true, Children = { textRow, badge } };
    ApplyStyle();
  }

  /// <summary>The owner sets it from its state. A tap runs a command and does not set it.</summary>
  public bool IsOn
  {
    get => (bool)GetValue(IsOnProperty);
    set => SetValue(IsOnProperty, value);
  }

  /// <summary>Runs on a tap while on. Without it, a tap on an on button does nothing, as on the open side of a card toggle.</summary>
  public ICommand? OffCommand
  {
    get => (ICommand?)GetValue(OffCommandProperty);
    set => SetValue(OffCommandProperty, value);
  }

  /// <summary>The title shown beside the icon while IsTextShown is true.</summary>
  public string? Text
  {
    get => (string?)GetValue(TextProperty);
    set => SetValue(TextProperty, value);
  }

  /// <summary>A CardToggleView sets it from the measured room in its row.</summary>
  public bool IsTextShown
  {
    get => (bool)GetValue(IsTextShownProperty);
    set => SetValue(IsTextShownProperty, value);
  }

  /// <summary>A count shown on the top right corner of the button, such as the number of new things behind the tab. Zero shows no badge.</summary>
  public int BadgeCount
  {
    get => (int)GetValue(BadgeCountProperty);
    set => SetValue(BadgeCountProperty, value);
  }

  internal bool HasText => !string.IsNullOrEmpty(Text);

  internal CountBadge Badge => badge;

  /// <summary>The room around the icon and the title. It is on the row, not on the button, so the badge reaches the corner.</summary>
  internal Thickness TextRowMargin => textRow.Margin;

  /// <summary>Command runs on a tap while off; OffCommand runs on a tap while on.</summary>
  protected override ICommand? CommandForTap => IsOn ? OffCommand : Command;

  /// <summary>The width the text adds to the icon-only button. Zero without text.</summary>
  public double MeasureTextWidth()
  {
    if (!HasText) return 0;

    // A hidden label can measure as zero on some platforms, so the last real width stays.
    RememberLabelWidth(MeasureLabelWidth());

    var iconOnlyWidth = Math.Max(MinimumWidthRequest, IconSize);
    return TextPadding.HorizontalThickness + IconSize + TextSpacing + lastLabelWidth - iconOnlyWidth;
  }

  /// <summary>The label's natural width. A test can give a fixed width.</summary>
  protected virtual double MeasureLabelWidth() => label.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;

  /// <summary>Keeps a real width from a measure, or from the laid-out label while it shows.</summary>
  internal void RememberLabelWidth(double labelWidth)
  {
    if (labelWidth > 0) lastLabelWidth = labelWidth;
  }

  private void ApplyStyle() => this.SetDynamicResource(StyleProperty, IsOn ? OnStyleKey : OffStyleKey);

  private void OnTextChanged(string? text)
  {
    label.Text = text;
    lastLabelWidth = 0;
    ApplyTextShown();
  }

  private void ApplyTextShown()
  {
    var shown = IsTextShown && HasText;
    label.IsVisible = shown;
    textRow.Margin = shown ? TextPadding : new Thickness(0);
  }
}
