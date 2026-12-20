namespace CodeSoupCafe.Maui.AgentUI.Tests;

using System.Runtime.CompilerServices;
using System.Text;
using System.Xml.Linq;
using global::AgentUI.Sample.Planner;
using Microsoft.Extensions.Time.Testing;
using SQLite;

internal static class SqliteTestInitializer
{
  [ModuleInitializer]
  internal static void Initialize() => SQLitePCL.Batteries_V2.Init();
}

/// <summary>The home planner sample (spec 020): its storage, view model, floor plan and share format.</summary>
public sealed class SamplePlannerTests : IAsyncDisposable
{
  private static readonly DateTimeOffset Start = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

  private readonly string temporaryDirectory;
  private readonly SQLiteAsyncConnection connection;
  private readonly FakeTimeProvider clock = new(Start);
  private readonly SqlitePlannerRepository repository;
  private readonly PlannerViewModel viewModel;

  public SamplePlannerTests()
  {
    temporaryDirectory = Path.Combine(Path.GetTempPath(), $"csc_planner_{Guid.NewGuid():N}");
    Directory.CreateDirectory(temporaryDirectory);
    connection = new SQLiteAsyncConnection(Path.Combine(temporaryDirectory, "planner.db"));
    repository = new SqlitePlannerRepository(connection, clock);
    viewModel = new PlannerViewModel(repository, clock);
  }

  [Fact]
  public async Task Starter_home_is_written_one_time()
  {
    await viewModel.LoadAsync();
    var count = viewModel.Tasks.Count;

    await new PlannerViewModel(repository, clock).LoadAsync();

    (await repository.GetRoomsAsync()).Should().Equal(StarterHome.Rooms);
    (await repository.GetTasksAsync()).Should().HaveCount(count);
  }

  [Fact]
  public async Task Every_starter_task_is_in_a_starter_room()
  {
    await viewModel.LoadAsync();

    viewModel.OpenCounts.Keys.Should().BeEquivalentTo(StarterHome.Rooms.Select(room => room.Id));
    viewModel.Tasks.Select(item => item.Title).Should().BeInAscendingOrder(StringComparer.CurrentCultureIgnoreCase);
  }

  [Fact]
  public async Task Added_task_keeps_its_day_after_a_new_start()
  {
    await viewModel.LoadAsync();
    var day = new DateOnly(2027, 1, 1);

    await viewModel.AddAsync(viewModel.Rooms[1], "  Hang the picture ", day);
    var restarted = new PlannerViewModel(new SqlitePlannerRepository(connection, clock), clock);
    await restarted.LoadAsync();

    var added = restarted.Tasks.Should().ContainSingle(item => item.Title == "Hang the picture").Subject;
    added.Room.Should().Be(viewModel.Rooms[1]);
    added.Task.DueDay.Should().Be(day);
  }

  [Fact]
  public async Task Done_task_stays_in_the_list_and_leaves_the_open_count()
  {
    await viewModel.LoadAsync();
    var item = viewModel.Tasks[0];
    var openBefore = viewModel.OpenCounts[item.Room.Id];

    await viewModel.ToggleDoneAsync(item);

    var done = viewModel.Tasks[0];
    done.Task.Should().Be(item.Task with { CompletedAt = Start.UtcDateTime });
    viewModel.OpenCounts[item.Room.Id].Should().Be(openBefore - 1);

    await viewModel.ToggleDoneAsync(done);

    viewModel.Tasks[0].Should().Be(item);
    viewModel.OpenCounts[item.Room.Id].Should().Be(openBefore);
  }

  [Fact]
  public async Task A_change_updates_only_the_row_of_its_task()
  {
    await viewModel.LoadAsync();
    var changes = 0;
    viewModel.Tasks.CollectionChanged += (_, _) => changes++;

    await viewModel.ToggleDoneAsync(viewModel.Tasks[3]);

    changes.Should().Be(1);
  }

  [Fact]
  public async Task Archived_task_leaves_the_list_and_keeps_its_row()
  {
    await viewModel.LoadAsync();
    var item = viewModel.Tasks[0];
    var count = viewModel.Tasks.Count;

    await viewModel.ArchiveAsync(item);

    viewModel.Tasks.Should().HaveCount(count - 1).And.NotContain(candidate => candidate.Task.Id == item.Task.Id);
    (await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM planner_tasks")).Should().Be(count);
    (await connection.ExecuteScalarAsync<int>("SELECT ArchiveReason FROM planner_tasks WHERE Id = ?", item.Task.Id)).Should().Be((int)TaskArchiveReason.ArchivedByUser);
  }

  [Fact]
  public async Task Selected_room_shows_its_tasks_by_due_day()
  {
    await viewModel.LoadAsync();

    viewModel.SelectRoom("garage");

    viewModel.RoomTasks.Should().OnlyContain(item => item.Room.Id == "garage");
    viewModel.RoomTasks.Select(item => item.Task.DueDay).Should().BeInAscendingOrder();
    viewModel.RoomTasks.Should().HaveCount(viewModel.Tasks.Count(item => item.Room.Id == "garage"));
  }

  [Fact]
  public async Task Change_of_a_missing_task_fails()
  {
    await viewModel.LoadAsync();

    await repository.Invoking(target => target.SetDoneAsync("missing", true)).Should().ThrowAsync<KeyNotFoundException>();
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void Floor_plan_has_one_group_for_each_room(bool isDark)
  {
    var plan = XDocument.Parse(FloorPlanSvg.Build(StarterHome.Rooms, isDark));

    plan.Descendants().Where(element => element.Name.LocalName == "g").Select(element => element.Attribute("id")!.Value)
      .Should().Equal(StarterHome.Rooms.Select(room => room.Id));
  }

  [Fact]
  public void Floor_plan_escapes_a_room_name_and_changes_with_the_theme()
  {
    PlannerRoom[] rooms = [StarterHome.Rooms[0] with { Name = "Tools & <toys>" }];

    var light = FloorPlanSvg.Build(rooms, isDark: false);

    XDocument.Parse(light).Descendants().Single(element => element.Name.LocalName == "text").Value.Should().Be("Tools & <toys>");
    light.Should().NotBe(FloorPlanSvg.Build(rooms, isDark: true));
  }

  [Fact]
  public void Shared_task_survives_the_round_trip()
  {
    var task = new PlannerTask("id", "bath", "Clean the \"good\" mirror", new DateOnly(2026, 12, 24));

    TaskShareCodec.TryDecode(TaskShareCodec.Encode(task)).Should().Be(new SharedTask("bath", "Clean the \"good\" mirror", new DateOnly(2026, 12, 24)));
  }

  [Theory]
  [InlineData("Hello from a QR code")]
  [InlineData("{}")]
  [InlineData("null")]
  public void Other_payload_is_not_a_task(string body) =>
    TaskShareCodec.TryDecode(Encoding.UTF8.GetBytes(body)).Should().BeNull();

  public async ValueTask DisposeAsync()
  {
    await connection.CloseAsync();
    try { Directory.Delete(temporaryDirectory, recursive: true); } catch (IOException) { }
  }
}
