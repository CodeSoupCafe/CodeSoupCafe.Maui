namespace AgentUI.Sample.Planner;

using System.Collections.Specialized;
using AgentUI.Sample.Resources.Strings;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.Controls;

/// <summary>The open tasks on a calendar, in the color of their room.</summary>
public sealed class DatesView : Grid
{
  private const string ModeIconName = "calendarToday";

  private readonly PlannerViewModel viewModel;
  private readonly CalendarView calendar;

  public DatesView(PlannerViewModel viewModel, PlannerActions actions)
  {
    this.viewModel = viewModel;
    Padding = 12;
    RowSpacing = 12;
    RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)];

    calendar = new CalendarView { SelectedDate = viewModel.Today.ToDateTime(TimeOnly.MinValue) };
    calendar.EventTapped += (_, calendarEvent) =>
    {
      if (viewModel.Tasks.FirstOrDefault(item => item.Task.Id == calendarEvent.Id) is { } item)
      {
        actions.OpenTaskMenu(calendar, item);
      }
    };

    var icon = IconSvg.FromMaterialName(ModeIconName);
    this.Add(SegmentedToggle.Create(
      [
        (icon, SampleStrings.MonthButton, () => calendar.Mode = CalendarViewMode.Month),
        (icon, SampleStrings.WeekButton, () => calendar.Mode = CalendarViewMode.Week),
        (icon, SampleStrings.DayButton, () => calendar.Mode = CalendarViewMode.Day),
      ],
      selectedIndex: 0), 0, 0);
    this.Add(calendar, 0, 1);

    Loaded += (_, _) =>
    {
      viewModel.Tasks.CollectionChanged -= OnTasksChanged;
      viewModel.Tasks.CollectionChanged += OnTasksChanged;
      ShowTasks();
    };
    Unloaded += (_, _) => viewModel.Tasks.CollectionChanged -= OnTasksChanged;
  }

  private void OnTasksChanged(object? sender, NotifyCollectionChangedEventArgs e) => ShowTasks();

  private void ShowTasks() =>
    calendar.Events = viewModel.Tasks
      .Where(item => !item.Task.IsDone)
      .Select(item => new CalendarEvent(item.Task.Id, item.Title, new DateTimeOffset(item.Task.DueDay.ToDateTime(TimeOnly.MinValue)), Color: Color.FromArgb(item.Room.AccentColor), Description: item.Room.Name))
      .ToList();
}
