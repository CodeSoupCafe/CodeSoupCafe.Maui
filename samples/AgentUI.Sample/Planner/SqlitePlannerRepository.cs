namespace AgentUI.Sample.Planner;

using System.Globalization;
using SQLite;

/// <summary>Keeps the home in the <c>planner_rooms</c> and <c>planner_tasks</c> tables, with typed sqlite-net queries.</summary>
public sealed class SqlitePlannerRepository(SQLiteAsyncConnection connection, TimeProvider timeProvider) : IPlannerRepository
{
  private const string RoomTableName = "planner_rooms";
  private const string TaskTableName = "planner_tasks";
  private const string TaskRoomIndexName = "idx_planner_tasks_room";
  private const string TaskArchivedIndexName = "idx_planner_tasks_archived";
  private const string TimestampFormat = "O";

  private readonly SemaphoreSlim initializeGate = new(1, 1);
  private bool isInitialized;

  public async Task<IReadOnlyList<PlannerRoom>> GetRoomsAsync(CancellationToken cancellationToken = default)
  {
    await InitializeAsync(cancellationToken);
    var rows = await connection.Table<RoomRow>().OrderBy(row => row.Position).ToListAsync();
    return rows.Select(row => new PlannerRoom(row.Id, row.Name, row.X, row.Y, row.Width, row.Height, row.AccentColor)).ToList();
  }

  public async Task AddStarterHomeAsync(IReadOnlyList<PlannerRoom> rooms, IReadOnlyList<PlannerTask> tasks, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(rooms);
    ArgumentNullException.ThrowIfNull(tasks);
    await InitializeAsync(cancellationToken);
    var now = Now();
    await connection.RunInTransactionAsync(transaction =>
    {
      if (transaction.Table<RoomRow>().Any())
      {
        return;
      }

      transaction.InsertAll(rooms.Select((room, position) => new RoomRow
      {
        Id = room.Id, Name = room.Name, X = room.X, Y = room.Y, Width = room.Width, Height = room.Height, AccentColor = room.AccentColor, Position = position,
      }), runInTransaction: false);
      transaction.InsertAll(tasks.Select(task => ToRow(task, now)), runInTransaction: false);
    });
  }

  public async Task<IReadOnlyList<PlannerTask>> GetTasksAsync(CancellationToken cancellationToken = default)
  {
    await InitializeAsync(cancellationToken);
    var rows = await connection.Table<TaskRow>().Where(row => row.ArchivedAt == null).ToListAsync();
    return rows.Select(ToTask).ToList();
  }

  public async Task<PlannerTask> AddTaskAsync(string roomId, string title, DateOnly dueDay, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(roomId);
    ArgumentException.ThrowIfNullOrWhiteSpace(title);
    await InitializeAsync(cancellationToken);
    var task = new PlannerTask(Guid.NewGuid().ToString("N"), roomId, title.Trim(), dueDay);
    await connection.InsertAsync(ToRow(task, Now()));
    return task;
  }

  public Task SetDoneAsync(string taskId, bool isDone, CancellationToken cancellationToken = default) =>
    UpdateTaskAsync(taskId, row => row.CompletedAt = isDone ? Now() : null, cancellationToken);

  public Task ArchiveAsync(string taskId, TaskArchiveReason reason, CancellationToken cancellationToken = default) =>
    UpdateTaskAsync(taskId, row =>
    {
      row.ArchivedAt = Now();
      row.ArchiveReason = reason;
    }, cancellationToken);

  private async Task UpdateTaskAsync(string taskId, Action<TaskRow> change, CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(taskId);
    await InitializeAsync(cancellationToken);
    await connection.RunInTransactionAsync(transaction =>
    {
      var row = transaction.Table<TaskRow>().FirstOrDefault(candidate => candidate.Id == taskId)
        ?? throw new KeyNotFoundException($"The planner has no task {taskId}.");
      change(row);
      transaction.Update(row);
    });
  }

  private async Task InitializeAsync(CancellationToken cancellationToken)
  {
    await initializeGate.WaitAsync(cancellationToken);
    try
    {
      if (isInitialized)
      {
        return;
      }

      await connection.CreateTableAsync<RoomRow>();
      await connection.CreateTableAsync<TaskRow>();
      isInitialized = true;
    }
    finally
    {
      initializeGate.Release();
    }
  }

  private string Now() => ToText(timeProvider.GetUtcNow().UtcDateTime);

  private static string ToText(DateTime utc) => utc.ToString(TimestampFormat, CultureInfo.InvariantCulture);

  private static DateTime ToUtc(string text) => DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

  private static TaskRow ToRow(PlannerTask task, string createdAt) => new()
  {
    Id = task.Id,
    RoomId = task.RoomId,
    Title = task.Title,
    DueAt = ToText(task.DueDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)),
    CreatedAt = createdAt,
    CompletedAt = task.CompletedAt is { } completedAt ? ToText(completedAt) : null,
  };

  private static PlannerTask ToTask(TaskRow row) =>
    new(row.Id, row.RoomId, row.Title, DateOnly.FromDateTime(ToUtc(row.DueAt)), row.CompletedAt is { } completedAt ? ToUtc(completedAt) : null);

  [Table(RoomTableName)]
  private sealed class RoomRow
  {
    [PrimaryKey]
    public string Id { get; set; } = string.Empty;

    [NotNull]
    public string Name { get; set; } = string.Empty;

    public int X { get; set; }

    public int Y { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }

    [NotNull]
    public string AccentColor { get; set; } = string.Empty;

    public int Position { get; set; }
  }

  [Table(TaskTableName)]
  private sealed class TaskRow
  {
    [PrimaryKey]
    public string Id { get; set; } = string.Empty;

    [NotNull, Indexed(Name = TaskRoomIndexName)]
    public string RoomId { get; set; } = string.Empty;

    [NotNull]
    public string Title { get; set; } = string.Empty;

    /// <summary>The due day at midnight UTC, so the day stays the same in every time zone.</summary>
    [NotNull]
    public string DueAt { get; set; } = string.Empty;

    [NotNull]
    public string CreatedAt { get; set; } = string.Empty;

    public string? CompletedAt { get; set; }

    [Indexed(Name = TaskArchivedIndexName)]
    public string? ArchivedAt { get; set; }

    public TaskArchiveReason? ArchiveReason { get; set; }
  }
}
