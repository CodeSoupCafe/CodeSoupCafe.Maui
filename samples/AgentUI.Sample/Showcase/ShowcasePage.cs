namespace AgentUI.Sample.Showcase;

using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Drawing;
using Microsoft.Maui.Controls.Shapes;

/// <summary>One showcase page. The popover overlay is last in the root grid, so InfoButton, InfoNotch, and menus find it.</summary>
public abstract class ShowcasePage : ContentPage
{
  private const double SectionSpacing = 16;
  private const double SectionPadding = 12;
  private const double SectionCornerRadius = 12;
  private const double TitleFontSize = 18;
  private const double DescriptionFontSize = 13;
  private const double DescriptionOpacity = 0.75;
  private const double ToggleSpacing = 6;

  private static readonly Color BannerTextLight = Color.FromArgb("#2B2540");

  private readonly Grid root = [];

  protected ShowcasePage(string title)
  {
    Title = title;
    Content = root;
  }

  /// <summary>The page's one popover menu.</summary>
  protected ActionMenuOverlay Overlay { get; } = new();

  /// <summary>A card with a title, a short description, and the content to try.</summary>
  public static Border Section(string title, string description, View content)
  {
    var stack = new VerticalStackLayout { Spacing = SectionSpacing / 2 };
    stack.Add(new Label { Text = title, FontAttributes = FontAttributes.Bold, FontSize = TitleFontSize });
    stack.Add(new Label { Text = description, FontSize = DescriptionFontSize, Opacity = DescriptionOpacity });
    stack.Add(content);
    var card = new Border { Padding = SectionPadding, StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = SectionCornerRadius }, Content = stack };
    card.SetAppTheme<Brush>(Border.StrokeProperty, new SolidColorBrush(Color.FromArgb("#DADCE0")), new SolidColorBrush(Color.FromArgb("#5F6368")));
    return card;
  }

  /// <summary>A banner that plays its intro when it loads. Its text has the color of the theme.</summary>
  public static ReflectionTextView Banner(string text, string mascotSource, double height)
  {
    var banner = new ReflectionTextView { Text = text, MascotSource = mascotSource, HeightRequest = height, WaitsForIntro = true };
    banner.SetAppThemeColor(ReflectionTextView.TextColorProperty, BannerTextLight, Colors.WhiteSmoke);
    banner.SetAppThemeColor(ReflectionTextView.BlurTextColorProperty, BannerTextLight, Colors.WhiteSmoke);
    banner.Loaded += (_, _) => banner.PlayIntro();
    return banner;
  }

  /// <summary>A switch with a caption.</summary>
  public static View Toggle(string text, bool isOn, Action<bool> changed)
  {
    var toggle = new Switch { IsToggled = isOn, VerticalOptions = LayoutOptions.Center };
    toggle.Toggled += (_, e) => changed(e.Value);
    var row = new HorizontalStackLayout { Spacing = ToggleSpacing };
    row.Add(toggle);
    row.Add(new Label { Text = text, VerticalOptions = LayoutOptions.Center });
    return row;
  }

  /// <summary>A button that runs an action.</summary>
  public static Button Action(string text, Action run)
  {
    var button = new Button { Text = text };
    button.Clicked += (_, _) => run();
    return button;
  }

  /// <summary>Items that wrap to the next line on a narrow screen.</summary>
  public static FlexLayout Wrap(params View[] items)
  {
    var flex = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Center };
    foreach (var item in items)
    {
      item.Margin = new Thickness(0, 0, 8, 8);
      flex.Add(item);
    }

    return flex;
  }

  /// <summary>Sections in a scroll view.</summary>
  protected void SetSections(params View[] sections)
  {
    var stack = new VerticalStackLayout { Padding = SectionSpacing, Spacing = SectionSpacing };
    foreach (var section in sections)
    {
      stack.Add(section);
    }

    SetBody(new ScrollView { Content = stack });
  }

  /// <summary>A body that must not scroll, such as a canvas or a list that scrolls by itself.</summary>
  protected void SetBody(View body)
  {
    root.Clear();
    root.Add(body);
    root.Add(Overlay);
  }
}
