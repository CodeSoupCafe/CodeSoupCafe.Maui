namespace CodeSoupCafe.Maui.Controls;

using CodeSoupCafe.Maui.Graphics;

/// <summary>A small info icon. A tap shows its Text in the page's ActionMenuOverlay, next to the icon. A second tap closes it.</summary>
public class InfoButton : SvgButton
{
  public const double DefaultIconSize = 20;

  // The Android minimum touch target.
  public const double MinimumTapSize = 48;

  public static readonly BindableProperty TextProperty = BindableProperty.Create(
    nameof(Text),
    typeof(string),
    typeof(InfoButton),
    propertyChanged: (bindable, _, value) => SemanticProperties.SetDescription(bindable, (string?)value));

  public InfoButton()
  {
    Source = CscIcons.Info;
    IconSize = DefaultIconSize;
    Padding = new Thickness(8);
    MinimumWidthRequest = MinimumTapSize;
    MinimumHeightRequest = MinimumTapSize;
    VerticalOptions = LayoutOptions.Center;
    this.SetDynamicResource(StyleProperty, NavigationMenuItem.PinStyleKey);
    Clicked += OnClicked;
  }

  public string? Text
  {
    get => (string?)GetValue(TextProperty);
    set => SetValue(TextProperty, value);
  }

  // A page without an overlay is a layout bug, so it fails loudly; SvgButton logs it.
  private void OnClicked(object? sender, EventArgs e)
  {
    var overlay = ActionMenuOverlay.FindFor(this)
      ?? throw new InvalidOperationException("InfoButton needs an ActionMenuOverlay on its page.");
    overlay.OpenMessage(this, Text!, this);
  }
}
