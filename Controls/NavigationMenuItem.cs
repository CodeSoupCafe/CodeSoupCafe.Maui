namespace CodeSoupCafe.Maui.Controls;

using System.ComponentModel;

/// <summary>The one menu item card: a Border around an icon and a title, in three sizes. Draws the flyout rows, the chart bar, the popover rows, and the strip.</summary>
public class NavigationMenuItem : Border
{
  public const string StyleKey = "CscMenuItemStyle";
  public const string SelectedStyleKey = "CscMenuItemSelectedStyle";
  public const string TitleStyleKey = "CscMenuItemTitleStyle";
  public const string CaptionStyleKey = "CscMenuItemCaptionStyle";
  public const string IconStyleKey = "CscIconStyle";

  public static readonly BindableProperty LinkProperty = BindableProperty.Create(
    nameof(Link),
    typeof(NavigationLink),
    typeof(NavigationMenuItem),
    propertyChanged: (bindable, oldValue, newValue) => ((NavigationMenuItem)bindable).OnLinkChanged(oldValue as NavigationLink, newValue as NavigationLink));

  public static readonly BindableProperty SizeProperty = BindableProperty.Create(
    nameof(Size),
    typeof(NavigationMenuItemSize),
    typeof(NavigationMenuItem),
    NavigationMenuItemSize.Row,
    propertyChanged: (bindable, _, _) => ((NavigationMenuItem)bindable).Build());

  public static readonly BindableProperty ShowTitleProperty = BindableProperty.Create(
    nameof(ShowTitle),
    typeof(bool),
    typeof(NavigationMenuItem),
    true,
    propertyChanged: (bindable, _, _) => ((NavigationMenuItem)bindable).Build());

  public static readonly BindableProperty IsSelectedProperty = BindableProperty.Create(
    nameof(IsSelected),
    typeof(bool),
    typeof(NavigationMenuItem),
    false,
    propertyChanged: (bindable, _, _) => ((NavigationMenuItem)bindable).ApplyStyle());

  private readonly Label title = new() { LineBreakMode = LineBreakMode.TailTruncation };
  private readonly Label glyph = new() { HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center };
  private readonly SvgIcon svg = new() { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true };

  public NavigationMenuItem()
  {
    svg.SetDynamicResource(StyleProperty, IconStyleKey);
    var tap = new TapGestureRecognizer();
    tap.Tapped += OnTapped;
    GestureRecognizers.Add(tap);
    ApplyStyle();
    Build();
  }

  /// <summary>Raised on a tap, before the link's command runs.</summary>
  public event EventHandler<NavigationLink>? Tapped;

  public NavigationLink? Link
  {
    get => (NavigationLink?)GetValue(LinkProperty);
    set => SetValue(LinkProperty, value);
  }

  public NavigationMenuItemSize Size
  {
    get => (NavigationMenuItemSize)GetValue(SizeProperty);
    set => SetValue(SizeProperty, value);
  }

  /// <summary>False hides the title. Compact then shows only the icon.</summary>
  public bool ShowTitle
  {
    get => (bool)GetValue(ShowTitleProperty);
    set => SetValue(ShowTitleProperty, value);
  }

  /// <summary>Follows Link.IsSelected. A list sets the link, not this.</summary>
  public bool IsSelected
  {
    get => (bool)GetValue(IsSelectedProperty);
    set => SetValue(IsSelectedProperty, value);
  }

  protected override void OnBindingContextChanged()
  {
    base.OnBindingContextChanged();
    if (BindingContext is NavigationLink link && Link is null)
    {
      Link = link;
    }
  }

  private void OnLinkChanged(NavigationLink? oldLink, NavigationLink? newLink)
  {
    if (oldLink is not null)
    {
      oldLink.PropertyChanged -= OnLinkPropertyChanged;
    }

    if (newLink is not null)
    {
      newLink.PropertyChanged += OnLinkPropertyChanged;
      // MAUI lets AutomationId be set once per element.
      AutomationId ??= newLink.AutomationId;
    }

    Build();
  }

  private void OnLinkPropertyChanged(object? sender, PropertyChangedEventArgs e)
  {
    if (e.PropertyName == nameof(NavigationLink.IsSelected))
    {
      IsSelected = Link?.IsSelected == true;
      return;
    }

    Build();
  }

  // A detached item lets go of its link, so a rebuilt list leaves no ghost subscribers.
  protected override void OnHandlerChanged()
  {
    base.OnHandlerChanged();
    if (Handler is null && Parent is null)
    {
      Link = null;
    }
  }

  private void OnTapped(object? sender, TappedEventArgs e) => Press();

  /// <summary>What a tap does: the Tapped event, then the link's command.</summary>
  internal void Press()
  {
    if (Link is not { } link)
    {
      return;
    }

    Tapped?.Invoke(this, link);
    link.Run();
  }

  private void ApplyStyle() => this.SetDynamicResource(StyleProperty, IsSelected ? SelectedStyleKey : StyleKey);

  // One build per change: the icon kind, the size, and the title all come from the link and the size.
  private void Build()
  {
    var link = Link;
    var size = Size;
    IsSelected = link?.IsSelected == true;
    title.Text = link?.Title;
    title.IsVisible = ShowTitle && !string.IsNullOrEmpty(link?.Title);
    title.SetDynamicResource(StyleProperty, size == NavigationMenuItemSize.Compact ? CaptionStyleKey : TitleStyleKey);

    var iconSize = NavigationMenuSizing.IconSizeFor(size);
    var hasGlyph = !string.IsNullOrEmpty(link?.Icon);
    glyph.Text = link?.Icon;
    glyph.IsVisible = hasGlyph;
    glyph.SetDynamicResource(StyleProperty, (link?.IconStyle ?? LinkIconStyle.NormalIcon).ToString());
    // The app style gives the font and color; the item gives the size, so every size class draws the same glyph size.
    glyph.FontSize = iconSize;
    glyph.Padding = 0;
    svg.Source = hasGlyph ? null : link?.IconSource;
    svg.IsVisible = !hasGlyph && !string.IsNullOrEmpty(link?.IconSource);
    svg.IconSize = iconSize;

    DetachChildren();
    Content = size switch
    {
      NavigationMenuItemSize.Row => BuildRow(),
      NavigationMenuItemSize.Card => BuildStack(NavigationMenuSizing.CardItemMinSize, 8),
      _ => BuildStack(NavigationMenuSizing.CompactItemWidth, 4),
    };
  }

  private View BuildRow()
  {
    WidthRequest = -1;
    MinimumWidthRequest = -1;
    MinimumHeightRequest = -1;
    HorizontalOptions = LayoutOptions.Fill;
    title.HorizontalTextAlignment = TextAlignment.Start;
    title.VerticalTextAlignment = TextAlignment.Center;
    title.HorizontalOptions = LayoutOptions.Fill;
    title.Margin = new Thickness(8, 0, 12, 0);
    // Auto, not star: a star column takes the full page width when a popover measures.
    var grid = new Grid { ColumnDefinitions = [new ColumnDefinition(44), new ColumnDefinition(GridLength.Auto)], Padding = new Thickness(4, 6) };
    grid.Add(IconHost(44), 0);
    grid.Add(title, 1);
    return grid;
  }

  private View BuildStack(double minSize, double padding)
  {
    var isCompact = Size == NavigationMenuItemSize.Compact;
    WidthRequest = isCompact ? NavigationMenuSizing.CompactItemWidth : -1;
    MinimumWidthRequest = isCompact ? -1 : minSize;
    MinimumHeightRequest = isCompact ? -1 : minSize;
    HorizontalOptions = isCompact ? LayoutOptions.Center : LayoutOptions.Start;
    title.HorizontalTextAlignment = TextAlignment.Center;
    title.VerticalTextAlignment = TextAlignment.Start;
    title.HorizontalOptions = LayoutOptions.Center;
    title.Margin = new Thickness(0, 2, 0, 0);
    var stack = new VerticalStackLayout { Padding = new Thickness(padding), Spacing = 0, VerticalOptions = LayoutOptions.Center };
    stack.Add(IconHost(NavigationMenuSizing.IconSizeFor(Size) + 8));
    stack.Add(title);
    return stack;
  }

  // Both icon views live in one host; only one is visible at a time.
  private Grid IconHost(double size) => new()
  {
    HeightRequest = size,
    WidthRequest = size,
    HorizontalOptions = LayoutOptions.Center,
    VerticalOptions = LayoutOptions.Center,
    Children = { glyph, svg },
  };

  // The views are reused across builds, so the old layout must give them up first.
  private void DetachChildren()
  {
    (glyph.Parent as Layout)?.Remove(glyph);
    (svg.Parent as Layout)?.Remove(svg);
    (title.Parent as Layout)?.Remove(title);
    Content = null;
  }
}
