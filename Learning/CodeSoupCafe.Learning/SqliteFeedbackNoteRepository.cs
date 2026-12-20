using System.Globalization;
using Microsoft.Extensions.Logging;
using SQLite;

namespace CodeSoupCafe.Learning;

/// <summary>Keeps feedback notes in the <c>feedback_notes</c> table of the host's database, with typed sqlite-net queries.</summary>
public sealed class SqliteFeedbackNoteRepository : IFeedbackNoteRepository
{
  private const string TableName = "feedback_notes";
  private const string SubjectIndexName = "idx_feedback_notes_subject";
  private const string TimestampFormat = "O";

  private readonly LearningTable<FeedbackNoteRow> table;
  private readonly TimeProvider timeProvider;
  private readonly ILogger<SqliteFeedbackNoteRepository>? logger;

  public SqliteFeedbackNoteRepository(
    ISqliteConnectionProvider connectionProvider,
    TimeProvider? timeProvider = null,
    ILogger<SqliteFeedbackNoteRepository>? logger = null)
  {
    table = new LearningTable<FeedbackNoteRow>(connectionProvider);
    this.timeProvider = timeProvider ?? TimeProvider.System;
    this.logger = logger;
  }

  public async Task<FeedbackNote> SaveAsync(string subjectId, string note, int? category = null, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(subjectId);
    ArgumentNullException.ThrowIfNull(note);
    if (category is null)
      ArgumentException.ThrowIfNullOrWhiteSpace(note);
    var database = await GetConnectionAsync(cancellationToken);
    var now = timeProvider.GetUtcNow().UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture);
    var text = note.Trim();

    FeedbackNoteRow? saved = null;
    await database.RunInTransactionAsync(transaction =>
    {
      var existing = transaction.Table<FeedbackNoteRow>().FirstOrDefault(row => row.SubjectId == subjectId);
      if (existing is null)
      {
        saved = new FeedbackNoteRow { Id = Guid.NewGuid().ToString("N"), SubjectId = subjectId, Note = text, Category = category, CreatedAt = now, UpdatedAt = now };
        transaction.Insert(saved);
        return;
      }

      existing.Note = text;
      existing.Category = category;
      existing.UpdatedAt = now;
      transaction.Update(existing);
      saved = existing;
    });

    logger?.LogInformation("Feedback notes: saved the note of subject {SubjectId}", subjectId);
    return ToNote(saved!);
  }

  public async Task<FeedbackNote?> GetAsync(string subjectId, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(subjectId);
    var database = await GetConnectionAsync(cancellationToken);
    var row = await database.Table<FeedbackNoteRow>().FirstOrDefaultAsync(candidate => candidate.SubjectId == subjectId);
    return row is null ? null : ToNote(row);
  }

  public async Task<IReadOnlyDictionary<string, FeedbackNote>> GetManyAsync(IReadOnlyCollection<string> subjectIds, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(subjectIds);
    if (subjectIds.Count == 0)
      return new Dictionary<string, FeedbackNote>(StringComparer.Ordinal);

    var database = await GetConnectionAsync(cancellationToken);
    // A List keeps the instance Contains, which sqlite-net turns into IN.
    var wanted = subjectIds.Distinct(StringComparer.Ordinal).ToList();
    var rows = await database.Table<FeedbackNoteRow>().Where(row => wanted.Contains(row.SubjectId)).ToListAsync();
    return rows.ToDictionary(row => row.SubjectId, ToNote, StringComparer.Ordinal);
  }

  private Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken) =>
    table.GetConnectionAsync(cancellationToken);

  private static FeedbackNote ToNote(FeedbackNoteRow row) =>
    new(row.SubjectId, row.Note, ParseUtc(row.CreatedAt), ParseUtc(row.UpdatedAt), row.Category);

  private static DateTime ParseUtc(string value) =>
    DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToUniversalTime();

  [Table(TableName)]
  private sealed class FeedbackNoteRow
  {
    [PrimaryKey, Column("id")] public string Id { get; set; } = string.Empty;
    [Indexed(Name = SubjectIndexName, Unique = true), Column("subject_id")] public string SubjectId { get; set; } = string.Empty;
    [Column("note")] public string Note { get; set; } = string.Empty;
    [Column("category")] public int? Category { get; set; }
    [Column("created_at")] public string CreatedAt { get; set; } = string.Empty;
    [Column("updated_at")] public string UpdatedAt { get; set; } = string.Empty;
  }
}
