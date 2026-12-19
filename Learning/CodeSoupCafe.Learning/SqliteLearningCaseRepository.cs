using Microsoft.Extensions.Logging;
using SQLite;

namespace CodeSoupCafe.Learning;

/// <summary>Keeps cases in the <c>learning_cases</c> table of the host's database, with typed sqlite-net queries.</summary>
public sealed class SqliteLearningCaseRepository : ILearningCaseRepository
{
  private const string TableName = "learning_cases";
  private const string SubjectIndexName = "idx_learning_cases_subject";
  private const string StateIndexName = "idx_learning_cases_state";

  private readonly LearningTable<CaseRow> table;
  private readonly TimeProvider timeProvider;
  private readonly ILogger<SqliteLearningCaseRepository>? logger;

  public SqliteLearningCaseRepository(
    ISqliteConnectionProvider connectionProvider,
    TimeProvider? timeProvider = null,
    ILogger<SqliteLearningCaseRepository>? logger = null)
  {
    table = new LearningTable<CaseRow>(connectionProvider);
    this.timeProvider = timeProvider ?? TimeProvider.System;
    this.logger = logger;
  }

  public async Task<LearningCase> SaveAsync(string subjectId, string question, ExpectedTargetType expectedType, string expectedName, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(subjectId);
    ArgumentException.ThrowIfNullOrWhiteSpace(question);
    ArgumentException.ThrowIfNullOrWhiteSpace(expectedName);
    var database = await table.GetConnectionAsync(cancellationToken);
    var now = UtcTimestamp.Now(timeProvider);
    var openState = (int)LearningCaseState.Open;

    CaseRow? saved = null;
    await database.RunInTransactionAsync(transaction =>
    {
      var existing = transaction.Table<CaseRow>().FirstOrDefault(row => row.SubjectId == subjectId);
      if (existing is null)
      {
        saved = new CaseRow
        {
          Id = Guid.NewGuid().ToString("N"),
          SubjectId = subjectId,
          Question = question,
          ExpectedType = (int)expectedType,
          ExpectedName = expectedName,
          State = openState,
          CreatedAt = now,
          UpdatedAt = now,
        };
        transaction.Insert(saved);
        return;
      }

      existing.Question = question;
      existing.ExpectedType = (int)expectedType;
      existing.ExpectedName = expectedName;
      existing.State = openState;
      existing.UpdatedAt = now;
      transaction.Update(existing);
      saved = existing;
    });

    logger?.LogInformation("Learning cases: saved the case of subject {SubjectId}", subjectId);
    return ToCase(saved!);
  }

  public async Task<LearningCase?> GetAsync(string subjectId, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(subjectId);
    var database = await table.GetConnectionAsync(cancellationToken);
    var row = await database.Table<CaseRow>().FirstOrDefaultAsync(candidate => candidate.SubjectId == subjectId);
    return row is null ? null : ToCase(row);
  }

  public async Task<IReadOnlyDictionary<string, LearningCase>> GetManyAsync(IReadOnlyCollection<string> subjectIds, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(subjectIds);
    if (subjectIds.Count == 0)
      return new Dictionary<string, LearningCase>(StringComparer.Ordinal);

    var database = await table.GetConnectionAsync(cancellationToken);
    // A List keeps the instance Contains, which sqlite-net turns into IN.
    var wanted = subjectIds.Distinct(StringComparer.Ordinal).ToList();
    var rows = await database.Table<CaseRow>().Where(row => wanted.Contains(row.SubjectId)).ToListAsync();
    return rows.ToDictionary(row => row.SubjectId, ToCase, StringComparer.Ordinal);
  }

  public async Task<IReadOnlyList<LearningCase>> GetByStateAsync(LearningCaseState state, CancellationToken cancellationToken = default)
  {
    var database = await table.GetConnectionAsync(cancellationToken);
    var wanted = (int)state;
    var rows = await database.Table<CaseRow>().Where(row => row.State == wanted).OrderBy(row => row.CreatedAt).ToListAsync();
    return rows.Select(ToCase).ToList();
  }

  public async Task<LearningCase?> SetStateAsync(string subjectId, LearningCaseState state, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(subjectId);
    var database = await table.GetConnectionAsync(cancellationToken);
    var now = UtcTimestamp.Now(timeProvider);

    CaseRow? saved = null;
    await database.RunInTransactionAsync(transaction =>
    {
      saved = transaction.Table<CaseRow>().FirstOrDefault(row => row.SubjectId == subjectId);
      if (saved is null)
        return;

      saved.State = (int)state;
      saved.UpdatedAt = now;
      transaction.Update(saved);
    });

    if (saved is null)
      return null;

    logger?.LogInformation("Learning cases: the case of subject {SubjectId} is now {State}", subjectId, state);
    return ToCase(saved);
  }

  private static LearningCase ToCase(CaseRow row) => new(
    row.SubjectId,
    row.Question,
    (ExpectedTargetType)row.ExpectedType,
    row.ExpectedName,
    (LearningCaseState)row.State,
    UtcTimestamp.Parse(row.CreatedAt),
    UtcTimestamp.Parse(row.UpdatedAt));

  [Table(TableName)]
  private sealed class CaseRow
  {
    [PrimaryKey, Column("id")] public string Id { get; set; } = string.Empty;
    [Indexed(Name = SubjectIndexName, Unique = true), Column("subject_id")] public string SubjectId { get; set; } = string.Empty;
    [Column("question")] public string Question { get; set; } = string.Empty;
    [Column("expected_type")] public int ExpectedType { get; set; }
    [Column("expected_name")] public string ExpectedName { get; set; } = string.Empty;
    [Indexed(Name = StateIndexName), Column("state")] public int State { get; set; }
    [Column("created_at")] public string CreatedAt { get; set; } = string.Empty;
    [Column("updated_at")] public string UpdatedAt { get; set; } = string.Empty;
  }
}
