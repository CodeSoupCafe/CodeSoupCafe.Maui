namespace AgentUI.Sample.Planner;

/// <summary>What a planner view asks its page to do.</summary>
/// <param name="Run">Runs a change and shows an error to the user when it fails.</param>
/// <param name="OpenTaskMenu">Opens the task's menu beside the view.</param>
public sealed record PlannerActions(Action<Func<Task>> Run, Action<VisualElement, PlannerTaskItem> OpenTaskMenu);
