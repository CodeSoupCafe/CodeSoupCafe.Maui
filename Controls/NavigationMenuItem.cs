namespace CodeSoupCafe.Maui.Controls;

using System.ComponentModel;
using System.Windows.Input;
using CodeSoupCafe.Maui.Graphics;

/// <summary>The one menu item card: a Border around an icon and a title, in three sizes. Draws the flyout rows, the chart bar, the popover rows, and the strip.</summary>
public class NavigationMenuItem : Border
{
  public const string StyleKey = "CscMenuItemStyle";
  public const string SelectedStyleKey = "CscMenuItemSelectedStyle";
  public const string TitleStyleKey = "CscMenuItemTitleStyle";
  public const string CaptionStyleKey = "CscMenuItemCaptionStyle";
  public const string IconStyleKey = "CscIconStyle";
  public const string HighlightIconStyleKey = "CscIconHighlightStyle";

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

  public static readonly BindableProperty CardSideProperty = BindableProperty.Create(
    nameof(CardSide),
    typeof(double),
    typeof(NavigationMenuItem),
    NavigationMenuSizing.CardItemMinSize,
    propertyChanged: (bindable, _, _) => ((NavigationMenuItem)bindable).Build());

  public static readonly BindableProperty IsSelectedProperty = BindableProperty.Create(
    nameof(IsSelected),
    typeof(bool),
    typeof(NavigationMenuItem),
    false,
    propertyChanged: (bindable, _, _) => ((NavigationMenuItem)bindable).ApplyStyle());

  public static readonly BindableProperty ItemStyleKeyProperty = BindableProperty.Create(
    nameof(ItemStyleKey),
    typeof(string),
    typeof(NavigationMenuItem),
    StyleKey,
    propertyChanged: (bindable, _, _) => ((NavigationMenuItem)bindable).ApplyStyle());

  public static readonly BindableProperty CanPinProperty = BindableProperty.Create(
    nameof(CanPin),
    typeof(bool),
    typeof(NavigationMenuItem),
    false,
    propertyChanged: (bindable, _, _) => ((NavigationMenuItem)bindable).Build());

  public static readonly BindableProperty PinCommandProperty = BindableProperty.Create(
    nameof(PinCommand),
    typeof(ICommand),
    typeof(NavigationMenuItem),
    propertyChanged: (bindable, _, value) => ((NavigationMenuItem)bindable).pin.Command = (ICommand?)value);

  public const string PinStyleKey = "CscIconButtonStyle";
  public const double PinIconSize = 16;
  // An unpinned link shows a faded pin.
  public const double UnpinnedOpacity = 0.35;

  private readonly SvgButton pin = new() { Source = CscIcons.Pin, IconSize = PinIconSize, Padding = new Thickness(6), HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start };
  private readonly Label title = new() { LineBreakMode = LineBreakMode.TailTruncation };
  // A row that opens a sub-menu ends in a chevron.
  private readonly Label chevron = new() { Text = SubMenuChevronText, VerticalTextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 8, 0), InputTransparent = true };
  public const string SubMenuChevronText = "›";
  private readonly Label glyph = new() { HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center };
  private readonly SvgIcon svg = new() { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
  private Func<View>? iconViewFactory;
  private View? iconView;

  public NavigationMenuItem()
  {
    pin.SetDynamicResource(StyleProperty, PinStyleKey);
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

  /// <summary>The minimum side of a Card. A list sets it from its width.</summary>
  public double CardSide
  {
    get => (double)GetValue(CardSideProperty);
    set => SetValue(CardSideProperty, value);
  }

  /// <summary>Follows Link.IsSelected. A list sets the link, not this.</summary>
  public bool IsSelected
  {
    get => (bool)GetValue(IsSelectedProperty);
    set => SetValue(IsSelectedProperty, value);
  }

  /// <summary>The style key of an unselected item. A popover menu uses one with no border.</summary>
  public string ItemStyleKey
  {
    get => (string)GetValue(ItemStyleKeyProperty);
    set => SetValue(ItemStyleKeyProperty, value);
  }

  /// <summary>True shows the pin on a Row or Card. Compact never shows it.</summary>
  public bool CanPin
  {
    get => (bool)GetValue(CanPinProperty);
    set => SetValue(CanPinProperty, value);
  }

  /// <summary>Runs on a pin tap, with the link. The item tap does not run.</summary>
  public ICommand? PinCommand
  {
    get => (ICommand?)GetValue(PinCommandProperty);
    set => SetValue(PinCommandProperty, value);
  }

  /// <summary>True when the item draws a pin at this size.</summary>
  public static bool ShowsPin(bool canPin, NavigationMenuItemSize size) => canPin && size != NavigationMenuItemSize.Compact;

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
      if (newLink.AutomationId is { } automationId)
      {
        pin.AutomationId ??= automationId + ".Pin";
      }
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

  // Some platforms send a pin tap to the item too. The pin runs its own command, so the item ignores that tap.
  private void OnTapped(object? sender, TappedEventArgs e)
  {
    if (pin.Parent is not null && IsInside(e.GetPosition(pin), pin.Width, pin.Height))
    {
      return;
    }

    Press();
  }

  /// <summary>The SvgIcon style key for a link icon style. A highlight link draws its SVG in the accent color.</summary>
  public static string SvgStyleKeyFor(LinkIconStyle? iconStyle) =>
    iconStyle == LinkIconStyle.HighlightIcon ? HighlightIconStyleKey : IconStyleKey;

  /// <summary>True when the point, relative to a view, lies inside its bounds.</summary>
  public static bool IsInside(Point? point, double width, double height) =>
    point is { } position && position.X >= 0 && position.Y >= 0 && position.X <= width && position.Y <= height;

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

  private void ApplyStyle() => this.SetDynamicResource(StyleProperty, IsSelected ? SelectedStyleKey : ItemStyleKey);

  // One build per change: the icon kind, the size, and the title all come from the link and the size.
  private void Build()
  {
    var link = Link;
    var size = Size;
    IsSelected = link?.IsSelected == true;
    title.Text = link?.Title;
    title.IsVisible = ShowTitle && !string.IsNullOrEmpty(link?.Title);
    title.SetDynamicResource(StyleProperty, size == NavigationMenuItemSize.Compact ? CaptionStyleKey : TitleStyleKey);

    var iconSize = size == NavigationMenuItemSize.Card ? NavigationMenuSizing.CardIconSizeFor(CardSide) : NavigationMenuSizing.IconSizeFor(size);
    UpdateIconView(link?.CreateIcon);
    var hasIconView = iconView is not null;
    var hasGlyph = !hasIconView && !string.IsNullOrEmpty(link?.Icon);
    glyph.Text = link?.Icon;
    glyph.IsVisible = hasGlyph;
    glyph.SetDynamicResource(StyleProperty, (link?.IconStyle ?? LinkIconStyle.NormalIcon).ToString());
    // The app style gives the font and color; the item gives the size, so every size class draws the same glyph size.
    glyph.FontSize = iconSize;
    glyph.Padding = 0;
    svg.SetDynamicResource(StyleProperty, SvgStyleKeyFor(link?.IconStyle));
    svg.Source = hasGlyph || hasIconView ? null : link?.IconSource;
    svg.IsVisible = !hasIconView && !hasGlyph && !string.IsNullOrEmpty(link?.IconSource);
    svg.IconSize = iconSize;
    var showPin = link is not null && ShowsPin(CanPin, size);
    pin.CommandParameter = link;
    pin.Opacity = link?.IsPinned == true ? 1 : UnpinnedOpacity;

    chevron.SetDynamicResource(StyleProperty, TitleStyleKey);

    DetachChildren();
    Content = size switch
    {
      NavigationMenuItemSize.Row => BuildRow(showPin, link?.HasChildren == true),
      NavigationMenuItemSize.Card => WithCornerPin(BuildStack(CardSide, 8, iconSize), showPin),
      _ => BuildStack(NavigationMenuSizing.CompactItemWidth, 4, iconSize),
    };
  }

  // The pin sits in the top right corner, over the card.
  private View WithCornerPin(View stack, bool showPin) => showPin ? new Grid { Children = { stack, pin } } : stack;

  private View BuildRow(bool showPin, bool opensSubMenu)
  {
    WidthRequest = -1;
    HeightRequest = -1;
    MinimumWidthRequest = -1;
    MinimumHeightRequest = -1;
    HorizontalOptions = LayoutOptions.Fill;
    title.HorizontalTextAlignment = TextAlignment.Start;
    title.VerticalTextAlignment = TextAlignment.Center;
    title.HorizontalOptions = LayoutOptions.Fill;
    title.Margin = new Thickness(8, 0, 12, 0);
    // Auto, not star: a star column takes the full page width when a popover measures. A popover never pins, so only a pinning row takes a star.
    var grid = new Grid { ColumnDefinitions = [new ColumnDefinition(44), new ColumnDefinition(showPin ? GridLength.Star : GridLength.Auto)], Padding = new Thickness(4, 6) };
    grid.Add(IconHost(44), 0);
    grid.Add(title, 1);
    if (showPin)
    {
      grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
      pin.VerticalOptions = LayoutOptions.Center;
      grid.Add(pin, 2);
    }

    if (opensSubMenu)
    {
      grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
      grid.Add(chevron, grid.ColumnDefinitions.Count - 1);
    }

    return grid;
  }

  private View BuildStack(double minSize, double padding, double iconSize)
  {
    var isCompact = Size == NavigationMenuItemSize.Compact;
    // Every card is the same square, so a long title ends in an ellipsis and does not widen its card.
    WidthRequest = minSize;
    HeightRequest = isCompact ? -1 : minSize;
    MinimumWidthRequest = -1;
    MinimumHeightRequest = -1;
    HorizontalOptions = isCompact ? LayoutOptions.Center : LayoutOptions.Start;
    title.HorizontalTextAlignment = TextAlignment.Center;
    title.VerticalTextAlignment = TextAlignment.Start;
    title.HorizontalOptions = LayoutOptions.Center;
    title.Margin = new Thickness(0, 2, 0, 0);
    title.MaxLines = 1;
    var stack = new VerticalStackLayout { Padding = new Thickness(padding), Spacing = 0, VerticalOptions = LayoutOptions.Center };
    stack.Add(IconHost(iconSize + 8));
    stack.Add(title);
    return stack;
  }

  // The link's icon view is built once per factory, so a rebuild keeps the same view.
  private void UpdateIconView(Func<View>? createIcon)
  {
    if (ReferenceEquals(createIcon, iconViewFactory))
    {
      return;
    }

    if (iconView?.Parent is Layout oldHost)
    {
      oldHost.Remove(iconView);
    }

    iconView = null;
    iconView = createIcon?.Invoke();
    iconViewFactory = createIcon;
    if (iconView is not null)
    {
      iconView.InputTransparent = true;
    }
  }

  // All icon views live in one host; only one is visible at a time.
  private Grid IconHost(double size)
  {
    var host = new Grid
    {
      HeightRequest = size,
      WidthRequest = size,
      HorizontalOptions = LayoutOptions.Center,
      VerticalOptions = LayoutOptions.Center,
      Children = { glyph, svg },
    };

    if (iconView is not null)
    {
      host.Add(iconView);
    }

    return host;
  }

  // The views are reused across builds, so the old layout must give them up first.
  private void DetachChildren()
  {
    (glyph.Parent as Layout)?.Remove(glyph);
    (svg.Parent as Layout)?.Remove(svg);
    if (iconView?.Parent is Layout iconHost)
    {
      iconHost.Remove(iconView);
    }

    (title.Parent as Layout)?.Remove(title);
    (pin.Parent as Layout)?.Remove(pin);
    (chevron.Parent as Layout)?.Remove(chevron);
    pin.VerticalOptions = LayoutOptions.Start;
    Content = null;
  }
}
