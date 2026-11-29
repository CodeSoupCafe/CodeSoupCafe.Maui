namespace CodeSoupCafe.Maui.Controls;

using Microsoft.Maui.Controls.Shapes;

/// <summary>A spinner with a message. With a Body it covers that body while IsLoading; without one it is an inline loading row that shows only while IsLoading. The spinner runs only while shown.</summary>
[ContentProperty(nameof(Body))]
public class LoadingOverlay : Grid
{
  public const string StyleKey = "CscLoadingStyle";
  public const double DefaultSpinnerSize = 24;
  public const double CardSpinnerSize = 32;
  public const double MessageSpacing = 12;
  public const double CardCornerRadius = 12;
  public static readonly Thickness CardPadding = new(24, 20);

  public static readonly BindableProperty IsLoadingProperty = BindableProperty.Create(
    nameof(IsLoading),
    typeof(bool),
    typeof(LoadingOverlay),
    true,
    propertyChanged: (bindable, _, _) => ((LoadingOverlay)bindable).ApplyLoading());

  public static readonly BindableProperty MessageProperty = BindableProperty.Create(
    nameof(Message),
    typeof(string),
    typeof(LoadingOverlay),
    propertyChanged: (bindable, _, _) => ((LoadingOverlay)bindable).ApplyMessage());

  public static readonly BindableProperty BodyProperty = BindableProperty.Create(
    nameof(Body),
    typeof(View),
    typeof(LoadingOverlay),
    propertyChanged: (bindable, oldValue, newValue) => ((LoadingOverlay)bindable).OnBodyChanged((View?)oldValue, (View?)newValue));

  public static readonly BindableProperty SpinnerColorProperty = BindableProperty.Create(
    nameof(SpinnerColor),
    typeof(Color),
    typeof(LoadingOverlay),
    propertyChanged: (bindable, _, value) => CopyOrClear(((LoadingOverlay)bindable).Spinner, ActivityIndicator.ColorProperty, value));

  public static readonly BindableProperty MessageColorProperty = BindableProperty.Create(
    nameof(MessageColor),
    typeof(Color),
    typeof(LoadingOverlay),
    propertyChanged: (bindable, _, value) => CopyOrClear(((LoadingOverlay)bindable).MessageLabel, Label.TextColorProperty, value));

  /// <summary>The spinner width and height. Unset uses 24 inline and 32 over a body; -1 is the platform size, as on WidthRequest.</summary>
  public static readonly BindableProperty SpinnerSizeProperty = BindableProperty.Create(
    nameof(SpinnerSize),
    typeof(double),
    typeof(LoadingOverlay),
    double.NaN,
    propertyChanged: (bindable, _, _) => ((LoadingOverlay)bindable).ApplyPlacement());

  public static readonly BindableProperty CoverColorProperty = BindableProperty.Create(
    nameof(CoverColor),
    typeof(Color),
    typeof(LoadingOverlay),
    Colors.Transparent,
    propertyChanged: (bindable, _, _) => ((LoadingOverlay)bindable).ApplyPlacement());

  public static readonly BindableProperty CardColorProperty = BindableProperty.Create(
    nameof(CardColor),
    typeof(Color),
    typeof(LoadingOverlay),
    Colors.Transparent,
    propertyChanged: (bindable, _, _) => ((LoadingOverlay)bindable).ApplyPlacement());

  private readonly HorizontalStackLayout row = new() { Spacing = MessageSpacing };
  private readonly Border card = new() { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = CardCornerRadius } };
  private readonly Grid cover = [];

  public LoadingOverlay()
  {
    this.SetDynamicResource(StyleProperty, StyleKey);
    Spinner.VerticalOptions = LayoutOptions.Center;
    MessageLabel.VerticalOptions = LayoutOptions.Center;
    MessageLabel.IsVisible = false;
    row.Children.Add(Spinner);
    row.Children.Add(MessageLabel);
    card.Content = row;
    cover.Add(card);
    Children.Add(cover);
    ApplyPlacement();
    ApplyLoading();
  }

  public ActivityIndicator Spinner { get; } = new() { WidthRequest = DefaultSpinnerSize, HeightRequest = DefaultSpinnerSize };

  public Label MessageLabel { get; } = new();

  public bool IsLoading
  {
    get => (bool)GetValue(IsLoadingProperty);
    set => SetValue(IsLoadingProperty, value);
  }

  public string? Message
  {
    get => (string?)GetValue(MessageProperty);
    set => SetValue(MessageProperty, value);
  }

  /// <summary>The content under the cover. Null makes an inline loading row.</summary>
  public View? Body
  {
    get => (View?)GetValue(BodyProperty);
    set => SetValue(BodyProperty, value);
  }

  public Color? SpinnerColor
  {
    get => (Color?)GetValue(SpinnerColorProperty);
    set => SetValue(SpinnerColorProperty, value);
  }

  public Color? MessageColor
  {
    get => (Color?)GetValue(MessageColorProperty);
    set => SetValue(MessageColorProperty, value);
  }

  public double SpinnerSize
  {
    get => (double)GetValue(SpinnerSizeProperty);
    set => SetValue(SpinnerSizeProperty, value);
  }

  /// <summary>The translucent fill over the body while loading.</summary>
  public Color CoverColor
  {
    get => (Color)GetValue(CoverColorProperty);
    set => SetValue(CoverColorProperty, value);
  }

  /// <summary>The card behind the spinner and message over a body.</summary>
  public Color CardColor
  {
    get => (Color)GetValue(CardColorProperty);
    set => SetValue(CardColorProperty, value);
  }

  /// <summary>True while the overlay covers a body; false for the inline row.</summary>
  public bool IsCovering => Body is not null;

  private void OnBodyChanged(View? oldBody, View? newBody)
  {
    if (oldBody is not null)
    {
      Children.Remove(oldBody);
    }

    if (newBody is not null)
    {
      Children.Insert(0, newBody);
    }

    ApplyPlacement();
    ApplyLoading();
  }

  // Over a body: a centered card on a translucent cover. Inline: the bare row at the start, so it sits in text flow.
  private void ApplyPlacement()
  {
    var covering = IsCovering;
    cover.BackgroundColor = covering ? CoverColor : Colors.Transparent;
    card.BackgroundColor = covering ? CardColor : Colors.Transparent;
    card.Padding = covering ? CardPadding : Thickness.Zero;
    card.HorizontalOptions = covering ? LayoutOptions.Center : LayoutOptions.Start;
    card.VerticalOptions = covering ? LayoutOptions.Center : LayoutOptions.Start;
    cover.HorizontalOptions = covering ? LayoutOptions.Fill : LayoutOptions.Start;
    cover.VerticalOptions = covering ? LayoutOptions.Fill : LayoutOptions.Start;
    var spinnerSize = double.IsNaN(SpinnerSize) ? (covering ? CardSpinnerSize : DefaultSpinnerSize) : SpinnerSize;
    Spinner.WidthRequest = spinnerSize;
    Spinner.HeightRequest = spinnerSize;
  }

  // The inline form owns its IsVisible, so a stopped row leaves no margin or stack spacing behind.
  private void ApplyLoading()
  {
    IsVisible = IsLoading || IsCovering;
    cover.IsVisible = IsLoading;
    Spinner.IsRunning = IsLoading;
    cover.InputTransparent = !IsCovering;
    if (Body is { } body)
    {
      SemanticProperties.SetHint(body, IsLoading ? Message : null);
    }
  }

  // A null color leaves the inner view to the app's implicit style.
  private static void CopyOrClear(BindableObject target, BindableProperty property, object? value)
  {
    if (value is null)
    {
      target.ClearValue(property);
    }
    else
    {
      target.SetValue(property, value);
    }
  }

  private void ApplyMessage()
  {
    MessageLabel.Text = Message;
    MessageLabel.IsVisible = !string.IsNullOrEmpty(Message);
    SemanticProperties.SetDescription(Spinner, Message);
  }
}
