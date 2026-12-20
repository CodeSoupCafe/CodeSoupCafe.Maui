namespace AgentUI.Sample.Planner;

using System.Globalization;

/// <summary>A task with its room, as a list row shows it.</summary>
public sealed record PlannerTaskItem(PlannerTask Task, PlannerRoom Room)
{
  private const string DayFormat = "ddd, MMM d";
  private const double OpenCheckOpacity = 0.25;

  public string Title => Task.Title;

  public string DetailText => $"{Room.Name} · {Task.DueDay.ToString(DayFormat, CultureInfo.CurrentCulture)}";

  /// <summary>The check mark is faint until the task is done.</summary>
  public double CheckOpacity => Task.IsDone ? 1 : OpenCheckOpacity;
}
