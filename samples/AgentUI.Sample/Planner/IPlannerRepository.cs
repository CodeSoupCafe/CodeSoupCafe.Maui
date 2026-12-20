namespace AgentUI.Sample.Planner;

/// <summary>The rooms and tasks of the home, in the app's SQLite file.</summary>
public interface IPlannerRepository
{
  Task<IReadOnlyList<PlannerRoom>> GetRoomsAsync(CancellationToken cancellationToken = default);

  /// <summary>Writes the starter home one time, when the database has no rooms.</summary>
  Task AddStarterHomeAsync(IReadOnlyList<PlannerRoom> rooms, IReadOnlyList<PlannerTask> tasks, CancellationToken cancellationToken = default);

  /// <summary>Every task that is not archived, open or done.</summary>
  Task<IReadOnlyList<PlannerTask>> GetTasksAsync(CancellationToken cancellationToken = default);

  Task<PlannerTask> AddTaskAsync(string roomId, string title, DateOnly dueDay, CancellationToken cancellationToken = default);

  Task SetDoneAsync(string taskId, bool isDone, CancellationToken cancellationToken = default);

  Task ArchiveAsync(string taskId, TaskArchiveReason reason, CancellationToken cancellationToken = default);
}
