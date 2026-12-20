namespace AgentUI.Sample.Planner;

using AgentUI.Sample.Resources.Strings;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Graphics;

/// <summary>One task: a check mark, the title with its room and day, and the menu button.</summary>
public sealed class TaskRowView : Grid
{
  private const double IconSize = 24;
  private const double DetailFontSize = 12;
  private const double DetailOpacity = 0.75;
  private const double RowMinimumHeight = 60;
  private const string CheckIconName = "check";
  private const string IconButtonStyleKey = "CscIconButtonStyle";

  public TaskRowView(PlannerViewModel viewModel, PlannerActions actions)
  {
    MinimumHeightRequest = RowMinimumHeight;
    Padding = new Thickness(12, 6);
    ColumnSpacing = 12;
    ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)];

    var check = new SvgButton { Source = IconSvg.FromMaterialName(CheckIconName), IconSize = IconSize, VerticalOptions = LayoutOptions.Center };
    check.SetDynamicResource(StyleProperty, IconButtonStyleKey);
    check.SetBinding(OpacityProperty, new Binding(nameof(PlannerTaskItem.CheckOpacity)));
    check.Command = new Command(() => WithItem(item => actions.Run(() => viewModel.ToggleDoneAsync(item))));
    SemanticProperties.SetDescription(check, SampleStrings.PlannerDoneDescription);

    var title = new Label { FontAttributes = FontAttributes.Bold };
    title.SetBinding(Label.TextProperty, new Binding(nameof(PlannerTaskItem.Title)));
    var detail = new Label { FontSize = DetailFontSize, Opacity = DetailOpacity };
    detail.SetBinding(Label.TextProperty, new Binding(nameof(PlannerTaskItem.DetailText)));

    var menu = new SvgButton { Source = CscIcons.MoreVertical, IconSize = IconSize, VerticalOptions = LayoutOptions.Center };
    menu.SetDynamicResource(StyleProperty, IconButtonStyleKey);
    menu.Command = new Command(() => WithItem(item => actions.OpenTaskMenu(menu, item)));
    SemanticProperties.SetDescription(menu, SampleStrings.PlannerMenuDescription);

    this.Add(check, 0);
    this.Add(new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { title, detail } }, 1);
    this.Add(menu, 2);
  }

  // A row is reused for other tasks, so each tap reads the task it shows now.
  private void WithItem(Action<PlannerTaskItem> use)
  {
    if (BindingContext is PlannerTaskItem item)
    {
      use(item);
    }
  }
}
