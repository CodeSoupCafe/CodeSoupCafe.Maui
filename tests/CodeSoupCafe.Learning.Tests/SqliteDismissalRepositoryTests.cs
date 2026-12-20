using CodeSoupCafe.Learning;
using Microsoft.Extensions.Time.Testing;
using SQLite;

namespace CodeSoupCafe.Learning.Tests;

public sealed class SqliteDismissalRepositoryTests : IAsyncDisposable
{
  private static readonly DateTimeOffset Start = new(2026, 12, 17, 9, 30, 0, TimeSpan.Zero);

  private readonly string temporaryDirectory;
  private readonly SQLiteAsyncConnection connection;
  private readonly FakeTimeProvider clock = new(Start);
  private readonly SqliteDismissalRepository repository;

  public SqliteDismissalRepositoryTests()
  {
    temporaryDirectory = Path.Combine(Path.GetTempPath(), $"csc_learning_{Guid.NewGuid():N}");
    Directory.CreateDirectory(temporaryDirectory);
    connection = new SQLiteAsyncConnection(Path.Combine(temporaryDirectory, "host.db"));
    repository = new SqliteDismissalRepository(new TestConnectionProvider(connection), clock);
  }

  [Fact]
  public async Task Dismiss_takes_every_subject_off_the_list()
  {
    await repository.DismissAsync(["answer-1", "answer-2"], DismissalReason.WontFix);

    (await repository.GetDismissedIdsAsync()).Should().BeEquivalentTo("answer-1", "answer-2");
    var dismissal = await repository.GetAsync("answer-1");
    dismissal.Should().Be(new Dismissal("answer-1", DismissalReason.WontFix, Start.UtcDateTime));
  }

  [Fact]
  public async Task Restore_puts_a_subject_back_and_keeps_its_row()
  {
    await repository.DismissAsync(["answer-1", "answer-2"], DismissalReason.WontFix);

    await repository.RestoreAsync("answer-1");

    (await repository.GetDismissedIdsAsync()).Should().Equal("answer-2");
    (await repository.GetAsync("answer-1")).Should().BeNull();
    (await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM learning_dismissals")).Should().Be(2);
  }

  [Fact]
  public async Task A_second_dismiss_gives_the_new_reason_and_works_after_a_restore()
  {
    await repository.DismissAsync(["answer-1"], DismissalReason.WontFix);
    await repository.RestoreAsync("answer-1");
    clock.Advance(TimeSpan.FromMinutes(5));

    await repository.DismissAsync(["answer-1"], DismissalReason.WorksNow);

    (await repository.GetAsync("answer-1"))!.Reason.Should().Be(DismissalReason.WorksNow);
    (await repository.GetDismissedIdsAsync()).Should().Equal("answer-1");
  }

  [Fact]
  public async Task Restore_of_a_subject_on_the_list_does_nothing()
  {
    await repository.RestoreAsync("answer-1");

    (await repository.GetDismissedIdsAsync()).Should().BeEmpty();
  }

  public async ValueTask DisposeAsync()
  {
    await connection.CloseAsync();
    try { Directory.Delete(temporaryDirectory, recursive: true); } catch (IOException) { }
  }

  private sealed class TestConnectionProvider(SQLiteAsyncConnection connection) : ISqliteConnectionProvider
  {
    public Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken = default) => Task.FromResult(connection);
  }
}
