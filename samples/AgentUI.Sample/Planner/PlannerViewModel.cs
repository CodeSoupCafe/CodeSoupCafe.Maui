namespace AgentUI.Sample.Planner;

using CodeSoupCafe.Maui.Collections;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

/// <summary>The home's rooms and tasks. Each change is saved first, then read back, so the lists always show what the database holds.</summary>
public sealed partial class PlannerViewModel(IPlannerRepository repository, TimeProvider timeProvider) : ReactiveObject
{
  // The same task after a change is the same row, so the list updates it in place.
  private static readonly IEqualityComparer<PlannerTaskItem> SameTask = EqualityComparer<PlannerTaskItem>.Create(
    (left, right) => left?.Task.Id == right?.Task.Id, item => item.Task.Id.GetHashCode(StringComparison.Ordinal));

  [Reactive]
  private IReadOnlyList<PlannerRoom> rooms = [];

  [Reactive]
  private PlannerRoom? selectedRoom;

  /// <summary>Open tasks per room id. A room with none has no entry.</summary>
  [Reactive]
  private IReadOnlyDictionary<string, int> openCounts = new Dictionary<string, int>();

  /// <summary>Every task, A to Z.</summary>
  public ObservableRangeCollection<PlannerTaskItem> Tasks { get; } = new(SameTask);

  /// <summary>The tasks of the selected room, the next due day first.</summary>
  public ObservableRangeCollection<PlannerTaskItem> RoomTasks { get; } = new(SameTask);

  public DateOnly Today => DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

  public async Task LoadAsync(CancellationToken cancellationToken = default)
  {
    await repository.AddStarterHomeAsync(StarterHome.Rooms, StarterHome.TasksFrom(Today), cancellationToken);
    Rooms = await repository.GetRoomsAsync(cancellationToken);
    SelectedRoom = Rooms.FirstOrDefault(room => room.Id == SelectedRoom?.Id) ?? Rooms[0];
    await RefreshAsync(cancellationToken);
  }

  public void SelectRoom(string? roomId)
  {
    if (Rooms.FirstOrDefault(room => room.Id == roomId) is { } room)
    {
      SelectedRoom = room;
      ShowRoomTasks();
    }
  }

  public async Task AddAsync(PlannerRoom room, string title, DateOnly dueDay, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(room);
    await repository.AddTaskAsync(room.Id, title, dueDay, cancellationToken);
    await RefreshAsync(cancellationToken);
  }

  public async Task ToggleDoneAsync(PlannerTaskItem item, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(item);
    await repository.SetDoneAsync(item.Task.Id, !item.Task.IsDone, cancellationToken);
    await RefreshAsync(cancellationToken);
  }

  public async Task ArchiveAsync(PlannerTaskItem item, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(item);
    await repository.ArchiveAsync(item.Task.Id, TaskArchiveReason.ArchivedByUser, cancellationToken);
    await RefreshAsync(cancellationToken);
  }

  private async Task RefreshAsync(CancellationToken cancellationToken)
  {
    var tasks = await repository.GetTasksAsync(cancellationToken);
    var roomsById = Rooms.ToDictionary(room => room.Id);
    var shownById = Tasks.ToDictionary(item => item.Task.Id);

    // A task that did not change keeps its item, so the list updates only the rows that did.
    PlannerTaskItem ItemFor(PlannerTask task)
    {
      var item = new PlannerTaskItem(task, roomsById[task.RoomId]);
      return shownById.TryGetValue(task.Id, out var shown) && shown == item ? shown : item;
    }

    Tasks.ReplaceRange(tasks.Select(ItemFor).OrderBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase).ToList());
    ShowRoomTasks();
    OpenCounts = tasks.Where(task => !task.IsDone).GroupBy(task => task.RoomId).ToDictionary(group => group.Key, group => group.Count());
  }

  private void ShowRoomTasks() =>
    RoomTasks.ReplaceRange(Tasks.Where(item => item.Room.Id == SelectedRoom?.Id).OrderBy(item => item.Task.DueDay).ToList());
}
