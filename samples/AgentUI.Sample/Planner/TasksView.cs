namespace AgentUI.Sample.Planner;

using System.Globalization;
using CodeSoupCafe.Maui.Controls;

/// <summary>Every task from A to Z, with a fast scroll bar, and the fields for a new task.</summary>
public sealed class TasksView : Grid
{
  private const double ScrollBarRoom = 24;

  private readonly PlannerViewModel viewModel;
  private readonly CollectionView list;
  private readonly FastScrollBar scrollBar = new() { HorizontalOptions = LayoutOptions.End };

  public TasksView(PlannerViewModel viewModel, PlannerActions actions)
  {
    this.viewModel = viewModel;
    Padding = new Thickness(12, 12, 12, 0);
    RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)];

    list = new CollectionView { Margin = new Thickness(0, 0, ScrollBarRoom, 0), ItemsSource = viewModel.Tasks, ItemTemplate = new DataTemplate(() => new TaskRowView(viewModel, actions)) };
    list.Scrolled += OnScrolled;
    scrollBar.DragMoved += (_, fraction) => ScrollToFraction(fraction);
    scrollBar.DragCompleted += (_, fraction) => ScrollToFraction(fraction);

    this.Add(new AddTaskView(viewModel, actions), 0, 0);
    this.Add(list, 0, 1);
    this.Add(scrollBar, 0, 1);
  }

  private void OnScrolled(object? sender, ItemsViewScrolledEventArgs e)
  {
    if (scrollBar.IsDragging || viewModel.Tasks.Count == 0)
    {
      return;
    }

    var visible = Math.Max(1, e.LastVisibleItemIndex - e.FirstVisibleItemIndex);
    var fraction = e.FirstVisibleItemIndex / (double)Math.Max(1, viewModel.Tasks.Count - visible);
    scrollBar.ShowAt(Math.Clamp(fraction, 0, 1));
    ShowLetter(Math.Clamp(e.FirstVisibleItemIndex, 0, viewModel.Tasks.Count - 1));
    scrollBar.HideSoon();
  }

  private void ScrollToFraction(double fraction)
  {
    if (viewModel.Tasks.Count == 0)
    {
      return;
    }

    var index = (int)Math.Round(fraction * (viewModel.Tasks.Count - 1));
    ShowLetter(index);
    list.ScrollTo(index, position: ScrollToPosition.Start, animate: false);
  }

  private void ShowLetter(int index) => scrollBar.SetBubbleText(StringInfo.GetNextTextElement(viewModel.Tasks[index].Title).ToUpperInvariant());
}
