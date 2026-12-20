namespace AgentUI.Sample.Planner;

using System.ComponentModel;
using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Graphics.Vector;

/// <summary>The floor plan with open task counts, and the tasks of the room the user taps.</summary>
public sealed class RoomsView : Grid
{
  private const double SideBySideMinimumWidth = 600;
  private const double RoomNameFontSize = 20;
  private const double ViewSpacing = 12;

  private readonly PlannerViewModel viewModel;
  private readonly VectorCanvasView canvas;
  private readonly RoomCountOverlay counts = new();
  private readonly View tasks;
  private bool? isWide;
  private bool isDark;

  public RoomsView(PlannerViewModel viewModel, PlannerActions actions)
  {
    this.viewModel = viewModel;
    Padding = ViewSpacing;
    RowSpacing = ViewSpacing;
    ColumnSpacing = ViewSpacing;

    canvas = new VectorCanvasView { ShowMinimap = true, Overlays = [new SelectionOverlay(), counts] };
    canvas.ElementTapped += (_, e) => viewModel.SelectRoom(e.ElementId);

    var name = new Label { FontSize = RoomNameFontSize, FontAttributes = FontAttributes.Bold };
    name.SetBinding(Label.TextProperty, new Binding($"{nameof(PlannerViewModel.SelectedRoom)}.{nameof(PlannerRoom.Name)}", source: viewModel));
    var list = new CollectionView { ItemsSource = viewModel.RoomTasks, ItemTemplate = new DataTemplate(() => new TaskRowView(viewModel, actions)) };
    var panel = new Grid { RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)] };
    panel.Add(name, 0, 0);
    panel.Add(list, 0, 1);
    tasks = panel;

    this.Add(canvas);
    this.Add(tasks);
    SizeChanged += (_, _) => Arrange(Width >= SideBySideMinimumWidth);

    Loaded += (_, _) =>
    {
      viewModel.PropertyChanged -= OnPlannerChanged;
      viewModel.PropertyChanged += OnPlannerChanged;
      counts.Counts = viewModel.OpenCounts;
      ShowSelection();
    };
    Unloaded += (_, _) => viewModel.PropertyChanged -= OnPlannerChanged;
    ThemePreference.Follow(this, dark =>
    {
      isDark = dark;
      ShowPlan();
    });
  }

  private void OnPlannerChanged(object? sender, PropertyChangedEventArgs e)
  {
    if (e.PropertyName == nameof(PlannerViewModel.OpenCounts))
    {
      counts.Counts = viewModel.OpenCounts;
    }
    else if (e.PropertyName == nameof(PlannerViewModel.Rooms))
    {
      ShowPlan();
    }
    else if (e.PropertyName == nameof(PlannerViewModel.SelectedRoom))
    {
      ShowSelection();
    }
  }

  private void ShowSelection() => canvas.SelectedElementId = viewModel.SelectedRoom?.Id;

  private void ShowPlan() => canvas.Source = viewModel.Rooms.Count == 0 ? null : FloorPlanSvg.Build(viewModel.Rooms, isDark);

  // Side by side on a tablet, an unfolded phone or a desktop; one above the other on a phone.
  private void Arrange(bool wide)
  {
    if (isWide == wide)
    {
      return;
    }

    isWide = wide;
    ColumnDefinitions = wide ? [new ColumnDefinition(new GridLength(3, GridUnitType.Star)), new ColumnDefinition(new GridLength(2, GridUnitType.Star))] : [new ColumnDefinition(GridLength.Star)];
    RowDefinitions = wide ? [new RowDefinition(GridLength.Star)] : [new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Star)];
    SetColumn((BindableObject)tasks, wide ? 1 : 0);
    SetRow((BindableObject)tasks, wide ? 0 : 1);
  }
}
