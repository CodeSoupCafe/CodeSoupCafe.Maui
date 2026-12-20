namespace AgentUI.Sample.Library;

using System.Globalization;
using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Graphics;

/// <summary>SvgIcon, SvgButton, ToggleIconButton, CardToggleView in both fits, InfoButton, and InfoNotch.</summary>
public sealed class IconsAndButtonsPage : ShowcasePage
{
  private const double IconSize = 32;
  private const double ToggleRowMinimumWidth = 80;
  private const string IconStyleKey = "CscIconStyle";
  private const string IconButtonStyleKey = "CscIconButtonStyle";

  private static readonly string[] LibraryIcons =
  [
    CscIcons.MoreVertical, CscIcons.Writing, CscIcons.ZoomToArea, CscIcons.Eye, CscIcons.Moon, CscIcons.ForwardArrow, CscIcons.Reload,
    CscIcons.RecycleBin, CscIcons.Close, CscIcons.Share, CscIcons.QrCodeScan, CscIcons.Pin, CscIcons.Info,
  ];

  private readonly Label tapCount = new();
  private int taps;

  public IconsAndButtonsPage()
    : base(SampleStrings.IconsPageTitle)
  {
    SetSections(
      Section(SampleStrings.SvgIconTitle, SampleStrings.SvgIconDescription, IconGallery()),
      Section(SampleStrings.SvgButtonTitle, SampleStrings.SvgButtonDescription, SvgButtonDemo()),
      Section(SampleStrings.ToggleIconButtonTitle, SampleStrings.ToggleIconButtonDescription, FramedToggle()),
      Section(SampleStrings.CardToggleShrinkTitle, SampleStrings.CardToggleShrinkDescription, ShrinkingToggle()),
      Section(SampleStrings.CardToggleScrollTitle, SampleStrings.CardToggleScrollDescription, ScrollingToggle()),
      Section(SampleStrings.InfoTitle, SampleStrings.InfoDescription, InfoDemo()));
  }

  private static View IconGallery()
  {
    var icons = LibraryIcons.Select(source => (View)new SvgIcon { Source = source, IconSize = IconSize }).ToList();
    icons.Add(new SvgIcon { Source = IconSvg.FromMaterialName("home"), IconSize = IconSize, TintColor = Colors.SeaGreen });
    icons.Add(new SvgIcon { Source = IconSvg.FromMaterialName("favorite"), IconSize = IconSize, TintColor = Colors.IndianRed });
    icons.ForEach(icon => icon.SetDynamicResource(StyleProperty, IconStyleKey));
    return Wrap([.. icons]);
  }

  private View SvgButtonDemo()
  {
    var button = new SvgButton { Source = CscIcons.Reload, IconSize = IconSize, Command = new Command(CountTap) };
    button.SetDynamicResource(StyleProperty, IconButtonStyleKey);
    tapCount.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.TapCountFormat, taps);
    return Wrap(button, tapCount);
  }

  private void CountTap()
  {
    taps++;
    tapCount.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.TapCountFormat, taps);
  }

  // One button in a card toggle makes a framed on/off button. A tap runs Command while off and OffCommand while on.
  private static View FramedToggle()
  {
    var state = new Label();
    var pin = new ToggleIconButton { Source = CscIcons.Pin, Text = SampleStrings.PinText };
    void Show() => state.Text = pin.IsOn ? SampleStrings.OnText : SampleStrings.OffText;
    pin.Command = new Command(() => { pin.IsOn = true; Show(); });
    pin.OffCommand = new Command(() => { pin.IsOn = false; Show(); });
    Show();
    var card = new CardToggleView { IsTextAlwaysShown = true };
    card.Buttons.Add(pin);
    return Wrap(card, state);
  }

  // The room view is the flexible column beside the toggle; with too little room the titles hide and the icons stay.
  private static View ShrinkingToggle()
  {
    var room = new Label { Text = SampleStrings.RoomText, VerticalOptions = LayoutOptions.Center, MinimumWidthRequest = ToggleRowMinimumWidth };
    var card = Segmented(new CardToggleView { RoomView = room, RoomMinimumWidth = ToggleRowMinimumWidth });
    var row = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 8 };
    row.Add(card, 0);
    row.Add(room, 1);
    return row;
  }

  private static View ScrollingToggle() =>
    new ScrollView { Orientation = ScrollOrientation.Horizontal, Content = Segmented(new CardToggleView { IsTextAlwaysShown = true }) };

  private static CardToggleView Segmented(CardToggleView card)
  {
    (string Icon, string Title)[] tabs = [(CscIcons.Eye, SampleStrings.SegmentView), (CscIcons.Writing, SampleStrings.SegmentEdit), (CscIcons.Share, SampleStrings.SegmentShare)];
    foreach (var (icon, title) in tabs)
    {
      var button = new ToggleIconButton { Source = icon, Text = title };
      button.Command = new Command(() =>
      {
        foreach (var other in card.Buttons)
        {
          other.IsOn = ReferenceEquals(other, button);
        }
      });
      card.Buttons.Add(button);
    }

    card.Buttons[0].IsOn = true;
    return card;
  }

  private static View InfoDemo()
  {
    var row = new Grid { Padding = new Thickness(12, 12, InfoNotch.TapSide, 12), ColumnDefinitions = [new ColumnDefinition(GridLength.Star)] };
    row.Add(new Label { Text = SampleStrings.InfoNotchRowText, VerticalOptions = LayoutOptions.Center });
    var notch = new InfoNotch { Text = SampleStrings.InfoNotchText };
    row.Add(notch);
    var card = new Border { Content = row, StrokeThickness = 1, Stroke = Colors.Gray };
    var stack = new VerticalStackLayout { Spacing = 12 };
    stack.Add(Wrap(new Label { Text = SampleStrings.InfoButtonRowText, VerticalOptions = LayoutOptions.Center }, new InfoButton { Text = SampleStrings.InfoButtonText }));
    stack.Add(card);
    return stack;
  }
}
