using Microsoft.Extensions.Logging;
using SQLite;

namespace CodeSoupCafe.Learning;

/// <summary>Keeps dismissals in the <c>learning_dismissals</c> table of the host's database, with typed sqlite-net queries.</summary>
public sealed class SqliteDismissalRepository : IDismissalRepository
{
  private const string TableName = "learning_dismissals";
  private const string SubjectIndexName = "idx_learning_dismissals_subject";
  private const string RestoredIndexName = "idx_learning_dismissals_restored";

  private readonly LearningTable<DismissalRow> table;
  private readonly TimeProvider timeProvider;
  private readonly ILogger<SqliteDismissalRepository>? logger;

  public SqliteDismissalRepository(
    ISqliteConnectionProvider connectionProvider,
    TimeProvider? timeProvider = null,
    ILogger<SqliteDismissalRepository>? logger = null)
  {
    table = new LearningTable<DismissalRow>(connectionProvider);
    this.timeProvider = timeProvider ?? TimeProvider.System;
    this.logger = logger;
  }

  public async Task DismissAsync(IReadOnlyCollection<string> subjectIds, DismissalReason reason, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(subjectIds);
    if (subjectIds.Count == 0)
      return;

    var database = await table.GetConnectionAsync(cancellationToken);
    var now = UtcTimestamp.Now(timeProvider);
    await database.RunInTransactionAsync(transaction =>
    {
      foreach (var subjectId in subjectIds.Distinct(StringComparer.Ordinal))
      {
        var existing = transaction.Table<DismissalRow>().FirstOrDefault(row => row.SubjectId == subjectId);
        if (existing is null)
        {
          transaction.Insert(new DismissalRow { Id = Guid.NewGuid().ToString("N"), SubjectId = subjectId, Reason = (int)reason, DismissedAt = now });
          continue;
        }

        existing.Reason = (int)reason;
        existing.DismissedAt = now;
        existing.RestoredAt = null;
        transaction.Update(existing);
      }
    });

    logger?.LogInformation("Learning dismissals: {Count} subjects are off the list, reason {Reason}", subjectIds.Count, reason);
  }

  public async Task RestoreAsync(string subjectId, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(subjectId);
    var database = await table.GetConnectionAsync(cancellationToken);
    var now = UtcTimestamp.Now(timeProvider);
    await database.RunInTransactionAsync(transaction =>
    {
      var existing = transaction.Table<DismissalRow>().FirstOrDefault(row => row.SubjectId == subjectId && row.RestoredAt == null);
      if (existing is null)
        return;

      existing.RestoredAt = now;
      transaction.Update(existing);
    });

    logger?.LogInformation("Learning dismissals: subject {SubjectId} is on the list again", subjectId);
  }

  public async Task<Dismissal?> GetAsync(string subjectId, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(subjectId);
    var database = await table.GetConnectionAsync(cancellationToken);
    var row = await database.Table<DismissalRow>().FirstOrDefaultAsync(candidate => candidate.SubjectId == subjectId && candidate.RestoredAt == null);
    return row is null ? null : new Dismissal(row.SubjectId, (DismissalReason)row.Reason, UtcTimestamp.Parse(row.DismissedAt));
  }

  public async Task<IReadOnlyList<string>> GetDismissedIdsAsync(CancellationToken cancellationToken = default)
  {
    var database = await table.GetConnectionAsync(cancellationToken);
    var rows = await database.Table<DismissalRow>().Where(row => row.RestoredAt == null).ToListAsync();
    return rows.Select(row => row.SubjectId).ToList();
  }

  [Table(TableName)]
  private sealed class DismissalRow
  {
    [PrimaryKey, Column("id")] public string Id { get; set; } = string.Empty;
    [Indexed(Name = SubjectIndexName, Unique = true), Column("subject_id")] public string SubjectId { get; set; } = string.Empty;
    [Column("reason")] public int Reason { get; set; }
    [Column("dismissed_at")] public string DismissedAt { get; set; } = string.Empty;

    /// <summary>Null while the subject is off the list.</summary>
    [Indexed(Name = RestoredIndexName), Column("restored_at")] public string? RestoredAt { get; set; }
  }
}
