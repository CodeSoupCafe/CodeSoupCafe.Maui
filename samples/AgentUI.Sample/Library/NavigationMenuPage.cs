namespace AgentUI.Sample.Library;

using System.Globalization;
using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;
using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Graphics;

/// <summary>NavigationMenuItem in its three sizes, NavigationMenuList with each size mode and pins, NavigationMenuStrip, and the full NavigationMenu.</summary>
public sealed class NavigationMenuPage : ShowcasePage
{
  private const double MenuHeight = 460;

  private readonly Label lastTap = new();

  public NavigationMenuPage()
    : base(SampleStrings.NavigationPageTitle)
  {
    lastTap.Text = SampleStrings.NothingTapped;
    SetSections(
      Section(SampleStrings.MenuItemTitle, SampleStrings.MenuItemDescription, ItemSizes()),
      Section(SampleStrings.MenuListTitle, SampleStrings.MenuListDescription, ListDemo()),
      Section(SampleStrings.MenuStripTitle, SampleStrings.MenuStripDescription, StripDemo()),
      Section(SampleStrings.MenuTitle, SampleStrings.MenuDescription, MenuDemo()),
      lastTap);
  }

  private IReadOnlyList<NavigationLink> Links(bool withContent)
  {
    (string Icon, string Title)[] entries =
    [
      (CscIcons.Eye, SampleStrings.LinkOverview), (CscIcons.Writing, SampleStrings.LinkNotes), (CscIcons.Share, SampleStrings.LinkShare),
      (CscIcons.QrCodeScan, SampleStrings.LinkScan), (CscIcons.Moon, SampleStrings.LinkNight), (CscIcons.Reload, SampleStrings.LinkSync),
    ];
    return entries.Select(entry =>
    {
      var link = new NavigationLink(entry.Icon, entry.Title, new Command(() => ShowTap(entry.Title)));
      if (withContent)
      {
        link.CreateContent = () => new Label { Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.LinkContentFormat, entry.Title), Padding = 16, FontSize = 18 };
      }

      return link;
    }).ToArray();
  }

  private void ShowTap(string title) => lastTap.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.LastTapFormat, title);

  private View ItemSizes()
  {
    var link = Links(withContent: false)[0];
    return Wrap(
      new NavigationMenuItem { Link = link, Size = NavigationMenuItemSize.Compact },
      new NavigationMenuItem { Link = link, Size = NavigationMenuItemSize.Row, WidthRequest = 220 },
      new NavigationMenuItem { Link = link, Size = NavigationMenuItemSize.Card });
  }

  private View ListDemo()
  {
    var list = new NavigationMenuList { Items = Links(withContent: false), CanPin = true, SizeMode = NavigationMenuSizeMode.Row };
    list.PinCommand = new Command<NavigationLink>(link => TogglePin(link, list.Items));
    var modes = new Picker { Title = SampleStrings.SizeModePickerTitle, ItemsSource = Enum.GetNames<NavigationMenuSizeMode>(), SelectedIndex = (int)NavigationMenuSizeMode.Row };
    modes.SelectedIndexChanged += (_, _) => list.SizeMode = (NavigationMenuSizeMode)modes.SelectedIndex;
    return new VerticalStackLayout { Spacing = 8, Children = { modes, list } };
  }

  // The app owns the pin state: it sets IsPinned and PinOrder, and the list moves the item.
  private static void TogglePin(NavigationLink link, IEnumerable<NavigationLink>? all)
  {
    link.IsPinned = !link.IsPinned;
    link.PinOrder = link.IsPinned ? (all?.Where(other => other.IsPinned).Select(other => other.PinOrder).DefaultIfEmpty(0).Max() ?? 0) + 1 : 0;
  }

  private View StripDemo()
  {
    var strip = new NavigationMenuStrip { Items = Links(withContent: false) };
    return new VerticalStackLayout
    {
      Spacing = 8,
      Children = { strip, Wrap(Action(SampleStrings.PreviousButton, strip.SelectPrevious), Action(SampleStrings.NextButton, strip.SelectNext)) },
    };
  }

  private View MenuDemo()
  {
    var menu = new NavigationMenu
    {
      HeightRequest = MenuHeight,
      Items = Links(withContent: true),
      Header = new Label { Text = SampleStrings.MenuHeaderText, FontSize = 22, FontAttributes = FontAttributes.Bold, Padding = 12 },
      BackLink = new NavigationLink(CscIcons.Close, SampleStrings.BackText, new Command(() => { })),
      CanPin = true,
      ShowsContentInPlace = true,
    };
    menu.PinCommand = new Command<NavigationLink>(link => TogglePin(link, menu.Items));
    menu.ContentRequested += async (_, link) => await DisplayAlertAsync(link.Title, SampleStrings.ContentRequestedText, SampleStrings.OkText);
    return new VerticalStackLayout
    {
      Spacing = 8,
      Children = { Toggle(SampleStrings.ContentInPlaceToggle, true, isOn => menu.ShowsContentInPlace = isOn), menu },
    };
  }
}
