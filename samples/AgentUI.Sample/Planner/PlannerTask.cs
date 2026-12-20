namespace AgentUI.Sample.Planner;

/// <summary>One thing to do in a room. A task is never deleted: archive sets a time and a reason.</summary>
public sealed record PlannerTask(string Id, string RoomId, string Title, DateOnly DueDay, DateTime? CompletedAt = null)
{
  public bool IsDone => CompletedAt is not null;
}

/// <summary>Why a task left the list.</summary>
public enum TaskArchiveReason
{
  ArchivedByUser = 1,
}
