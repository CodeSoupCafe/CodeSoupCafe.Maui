namespace AgentUI.Sample.Planner;

using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;

/// <summary>The fields for a new task: what, where and when.</summary>
public sealed class AddTaskView : ContentView
{
  private const double TitleWidth = 220;

  private readonly PlannerViewModel viewModel;
  private readonly PlannerActions actions;
  private readonly Entry title = new() { Placeholder = SampleStrings.PlannerNewTaskPlaceholder, WidthRequest = TitleWidth, ReturnType = ReturnType.Done };
  private readonly Picker room = new() { Title = SampleStrings.PlannerRoomPickerTitle, ItemDisplayBinding = new Binding(nameof(PlannerRoom.Name)) };
  private readonly DatePicker dueDay = new();

  public AddTaskView(PlannerViewModel viewModel, PlannerActions actions)
  {
    this.viewModel = viewModel;
    this.actions = actions;
    room.SetBinding(Picker.ItemsSourceProperty, new Binding(nameof(PlannerViewModel.Rooms), source: viewModel));
    room.SetBinding(Picker.SelectedItemProperty, new Binding(nameof(PlannerViewModel.SelectedRoom), BindingMode.OneWay, source: viewModel));
    dueDay.Date = viewModel.Today.ToDateTime(TimeOnly.MinValue);
    title.Completed += (_, _) => Add();
    Content = ShowcasePage.Wrap(title, room, dueDay, ShowcasePage.Action(SampleStrings.PlannerAddButton, Add));
  }

  private void Add()
  {
    if (string.IsNullOrWhiteSpace(title.Text) || room.SelectedItem is not PlannerRoom chosenRoom || dueDay.Date is not { } day)
    {
      title.Focus();
      return;
    }

    var text = title.Text;
    actions.Run(async () =>
    {
      await viewModel.AddAsync(chosenRoom, text, DateOnly.FromDateTime(day));
      title.Text = string.Empty;
    });
  }
}
