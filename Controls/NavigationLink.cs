namespace CodeSoupCafe.Maui.Controls;

using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;

/// <summary>One menu item: an icon, a title, and the command a tap runs. The one model for the flyout, the chart bar, the popover rows, and the strip.</summary>
public partial class NavigationLink : ObservableObject
{
  [ObservableProperty]
  private string? title;

  /// <summary>A font glyph, drawn with the app's Label style named by <see cref="IconStyle"/>. Empty when the icon is an SVG.</summary>
  [ObservableProperty]
  private string? icon;

  /// <summary>A CscIcons constant or an SVG file name in the app package. Used when <see cref="Icon"/> is empty.</summary>
  [ObservableProperty]
  private string? iconSource;

  /// <summary>Builds a view that draws the icon, such as a live picture. When set, it takes the place of <see cref="Icon"/> and <see cref="IconSource"/>.</summary>
  [ObservableProperty]
  private Func<View>? createIcon;

  [ObservableProperty]
  private LinkIconStyle iconStyle = LinkIconStyle.NormalIcon;

  [ObservableProperty]
  private ICommand? command;

  [ObservableProperty]
  private object? commandParameter;

  [ObservableProperty]
  private string? automationId;

  [ObservableProperty]
  private bool isSelected;

  /// <summary>True puts the link ahead of the unpinned links. The app sets it and stores it.</summary>
  [ObservableProperty]
  private bool isPinned;

  /// <summary>The place among the pinned links, lowest first. Unpinned links ignore it.</summary>
  [ObservableProperty]
  private int pinOrder;

  /// <summary>Builds the view a NavigationMenu shows in place for this link. Null: the link only runs its command.</summary>
  [ObservableProperty]
  private Func<View>? createContent;

  /// <summary>True builds the content one time and shows it again as it was. False builds a new view on each visit, such as for a web page.</summary>
  [ObservableProperty]
  private bool keepsContent = true;

  /// <summary>The links of a sub-menu. A popover row with children opens them in place; a button can open them as its own menu.</summary>
  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(HasChildren))]
  private IReadOnlyList<NavigationLink>? children;

  public NavigationLink()
  {
  }

  public NavigationLink(string? iconSource, string title, ICommand command, object? commandParameter = null, string? automationId = null)
  {
    this.iconSource = iconSource;
    this.title = title;
    this.command = command;
    this.commandParameter = commandParameter;
    this.automationId = automationId;
  }

  /// <summary>The same link with another command parameter, for a per-item menu row.</summary>
  public NavigationLink WithParameter(object? parameter) => new()
  {
    Title = Title,
    Icon = Icon,
    IconSource = IconSource,
    CreateIcon = CreateIcon,
    IconStyle = IconStyle,
    Command = Command,
    CommandParameter = parameter,
    AutomationId = AutomationId,
    IsSelected = IsSelected,
    IsPinned = IsPinned,
    PinOrder = PinOrder,
    CreateContent = CreateContent,
    KeepsContent = KeepsContent,
    Children = Children,
  };

  public bool HasContent => CreateContent is not null;

  public bool HasChildren => Children is { Count: > 0 };

  public bool CanRun() => Command?.CanExecute(CommandParameter) == true;

  public void Run()
  {
    if (CanRun())
    {
      Command!.Execute(CommandParameter);
    }
  }
}
