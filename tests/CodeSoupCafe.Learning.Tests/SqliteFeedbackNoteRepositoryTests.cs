using System.Runtime.CompilerServices;
using CodeSoupCafe.Learning;
using Microsoft.Extensions.Time.Testing;
using SQLite;

namespace CodeSoupCafe.Learning.Tests;

internal static class SqliteTestInitializer
{
  [ModuleInitializer]
  internal static void Initialize() => SQLitePCL.Batteries_V2.Init();
}

public sealed class SqliteFeedbackNoteRepositoryTests : IAsyncDisposable
{
  private static readonly DateTimeOffset Start = new(2026, 12, 17, 9, 30, 0, TimeSpan.Zero);

  private readonly string temporaryDirectory;
  private readonly SQLiteAsyncConnection connection;
  private readonly FakeTimeProvider clock = new(Start);
  private readonly SqliteFeedbackNoteRepository repository;

  public SqliteFeedbackNoteRepositoryTests()
  {
    temporaryDirectory = Path.Combine(Path.GetTempPath(), $"csc_learning_{Guid.NewGuid():N}");
    Directory.CreateDirectory(temporaryDirectory);
    connection = new SQLiteAsyncConnection(Path.Combine(temporaryDirectory, "host.db"));
    repository = new SqliteFeedbackNoteRepository(new TestConnectionProvider(connection), clock);
  }

  [Fact]
  public async Task Save_then_get_returns_the_note_with_utc_times()
  {
    await repository.SaveAsync("answer-1", "  It named the wrong city.  ");

    var note = await repository.GetAsync("answer-1");

    note.Should().NotBeNull();
    note!.Note.Should().Be("It named the wrong city.");
    note.CreatedAt.Should().Be(Start.UtcDateTime);
    note.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
    note.UpdatedAt.Should().Be(Start.UtcDateTime);
  }

  [Fact]
  public async Task A_category_is_kept_and_needs_no_text()
  {
    await repository.SaveAsync("answer-1", string.Empty, category: 3);

    var note = (await repository.GetManyAsync(["answer-1"]))["answer-1"];

    note.Category.Should().Be(3);
    note.Note.Should().BeEmpty();
  }

  [Fact]
  public async Task Times_are_stored_as_utc_round_trip_strings()
  {
    await repository.SaveAsync("answer-1", "Too long.");

    var stored = await connection.ExecuteScalarAsync<string>("SELECT created_at FROM feedback_notes");

    stored.Should().Be("2026-12-17T09:30:00.0000000Z");
  }

  [Fact]
  public async Task A_second_save_for_the_same_subject_updates_the_one_row()
  {
    await repository.SaveAsync("answer-1", "First words.");
    clock.Advance(TimeSpan.FromMinutes(5));

    var updated = await repository.SaveAsync("answer-1", "Better words.");

    updated.Note.Should().Be("Better words.");
    updated.CreatedAt.Should().Be(Start.UtcDateTime);
    updated.UpdatedAt.Should().Be(Start.UtcDateTime.AddMinutes(5));
    (await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM feedback_notes")).Should().Be(1);
  }

  [Fact]
  public async Task Get_many_returns_only_the_subjects_that_have_a_note()
  {
    await repository.SaveAsync("answer-1", "Wrong city.");
    await repository.SaveAsync("answer-3", "Made up a date.");

    var notes = await repository.GetManyAsync(["answer-1", "answer-2", "answer-3"]);

    notes.Keys.Should().BeEquivalentTo("answer-1", "answer-3");
    notes["answer-3"].Note.Should().Be("Made up a date.");
  }

  [Fact]
  public async Task Get_many_with_no_subjects_is_empty()
  {
    var notes = await repository.GetManyAsync([]);

    notes.Should().BeEmpty();
  }

  [Fact]
  public async Task Get_returns_null_for_a_subject_with_no_note()
  {
    (await repository.GetAsync("answer-9")).Should().BeNull();
  }

  [Fact]
  public async Task Save_rejects_an_empty_note()
  {
    var save = () => repository.SaveAsync("answer-1", "   ");

    await save.Should().ThrowAsync<ArgumentException>();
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
