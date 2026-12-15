namespace CodeSoupCafe.Maui.Controls;

using System.Globalization;

/// <summary>A small pill with a count, for the corner of an icon. A count of zero hides it.</summary>
public class CountBadge : Border
{
  public const string StyleKey = "CscCountBadgeStyle";
  public const string TextStyleKey = "CscCountBadgeTextStyle";
  public const double Size = 16;
  // A count over the limit shows as the limit and a plus sign, so the badge stays small.
  public const int CountLimit = 99;
  public const string OverLimitSuffix = "+";

  public static readonly BindableProperty CountProperty = BindableProperty.Create(
    nameof(Count),
    typeof(int),
    typeof(CountBadge),
    0,
    propertyChanged: (bindable, _, _) => ((CountBadge)bindable).ApplyCount());

  private readonly Label text = new() { HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center };

  public CountBadge()
  {
    HorizontalOptions = LayoutOptions.End;
    VerticalOptions = LayoutOptions.Start;
    MinimumWidthRequest = Size;
    HeightRequest = Size;
    InputTransparent = true;
    Content = text;
    this.SetDynamicResource(StyleProperty, StyleKey);
    text.SetDynamicResource(StyleProperty, TextStyleKey);
    ApplyCount();
  }

  public int Count
  {
    get => (int)GetValue(CountProperty);
    set => SetValue(CountProperty, value);
  }

  /// <summary>The badge text for a count: the number, or the limit and a plus sign for a larger count.</summary>
  public static string TextFor(int count) =>
    count > CountLimit
      ? CountLimit.ToString(CultureInfo.CurrentCulture) + OverLimitSuffix
      : count.ToString(CultureInfo.CurrentCulture);

  private void ApplyCount()
  {
    IsVisible = Count > 0;
    text.Text = TextFor(Count);
    // A screen reader says the count; the button it lies on says what the count is for.
    SemanticProperties.SetDescription(this, text.Text);
  }
}
