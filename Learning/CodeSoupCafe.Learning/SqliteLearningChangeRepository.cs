using Microsoft.Extensions.Logging;
using SQLite;

namespace CodeSoupCafe.Learning;

/// <summary>Keeps changes in the <c>learning_changes</c> table of the host's database, with typed sqlite-net queries.</summary>
public sealed class SqliteLearningChangeRepository : ILearningChangeRepository
{
  private const string TableName = "learning_changes";
  private const string CaseIndexName = "idx_learning_changes_case";
  private const string StateIndexName = "idx_learning_changes_state";

  private readonly LearningTable<ChangeRow> table;
  private readonly TimeProvider timeProvider;
  private readonly ILogger<SqliteLearningChangeRepository>? logger;

  public SqliteLearningChangeRepository(
    ISqliteConnectionProvider connectionProvider,
    TimeProvider? timeProvider = null,
    ILogger<SqliteLearningChangeRepository>? logger = null)
  {
    table = new LearningTable<ChangeRow>(connectionProvider);
    this.timeProvider = timeProvider ?? TimeProvider.System;
    this.logger = logger;
  }

  public async Task<LearningChange> AddAsync(
    string caseSubjectId,
    int changeType,
    string target,
    string? oldValue,
    string? newValue,
    string? testResult,
    CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(caseSubjectId);
    ArgumentException.ThrowIfNullOrWhiteSpace(target);
    var database = await table.GetConnectionAsync(cancellationToken);
    var now = UtcTimestamp.Now(timeProvider);
    var row = new ChangeRow
    {
      Id = Guid.NewGuid().ToString("N"),
      CaseSubjectId = caseSubjectId,
      ChangeType = changeType,
      Target = target,
      OldValue = oldValue,
      NewValue = newValue,
      State = (int)LearningChangeState.Proposed,
      ApprovedBy = (int)ChangeApprover.None,
      TestResult = testResult,
      CreatedAt = now,
      UpdatedAt = now,
    };
    await database.InsertAsync(row);

    logger?.LogInformation("Learning changes: stored change {ChangeId} of subject {SubjectId}", row.Id, caseSubjectId);
    return ToChange(row);
  }

  public async Task<LearningChange?> GetAsync(string changeId, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(changeId);
    var database = await table.GetConnectionAsync(cancellationToken);
    var row = await database.Table<ChangeRow>().FirstOrDefaultAsync(candidate => candidate.Id == changeId);
    return row is null ? null : ToChange(row);
  }

  public async Task<IReadOnlyList<LearningChange>> GetForCaseAsync(string caseSubjectId, CancellationToken cancellationToken = default)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(caseSubjectId);
    var database = await table.GetConnectionAsync(cancellationToken);
    var rows = await database.Table<ChangeRow>()
      .Where(row => row.CaseSubjectId == caseSubjectId)
      .OrderByDescending(row => row.CreatedAt)
      .ToListAsync();
    return rows.Select(ToChange).ToList();
  }

  public async Task<IReadOnlyList<LearningChange>> GetByStateAsync(LearningChangeState state, CancellationToken cancellationToken = default)
  {
    var database = await table.GetConnectionAsync(cancellationToken);
    var wanted = (int)state;
    var rows = await database.Table<ChangeRow>()
      .Where(row => row.State == wanted)
      .OrderByDescending(row => row.UpdatedAt)
      .ToListAsync();
    return rows.Select(ToChange).ToList();
  }

  public Task<LearningChange?> ApproveAsync(string changeId, ChangeApprover approvedBy, CancellationToken cancellationToken = default) =>
    UpdateAsync(
      changeId,
      row =>
      {
        row.State = (int)LearningChangeState.Approved;
        row.ApprovedBy = (int)approvedBy;
      },
      cancellationToken);

  public Task<LearningChange?> SetStateAsync(string changeId, LearningChangeState state, CancellationToken cancellationToken = default) =>
    UpdateAsync(changeId, row => row.State = (int)state, cancellationToken);

  public Task<LearningChange?> SetValuesAsync(
    string changeId, string? oldValue, string? newValue, string? testResult, CancellationToken cancellationToken = default) =>
    UpdateAsync(
      changeId,
      row =>
      {
        row.OldValue = oldValue;
        row.NewValue = newValue;
        row.TestResult = testResult;
      },
      cancellationToken,
      onlyInState: LearningChangeState.Proposed);

  private async Task<LearningChange?> UpdateAsync(
    string changeId, Action<ChangeRow> edit, CancellationToken cancellationToken, LearningChangeState? onlyInState = null)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(changeId);
    var database = await table.GetConnectionAsync(cancellationToken);
    var now = UtcTimestamp.Now(timeProvider);

    ChangeRow? saved = null;
    await database.RunInTransactionAsync(transaction =>
    {
      saved = transaction.Table<ChangeRow>().FirstOrDefault(row => row.Id == changeId);
      if (onlyInState is { } state && saved?.State != (int)state)
        saved = null;
      if (saved is null)
        return;

      edit(saved);
      saved.UpdatedAt = now;
      transaction.Update(saved);
    });

    if (saved is null)
      return null;

    logger?.LogInformation("Learning changes: change {ChangeId} is updated, state {State}", changeId, (LearningChangeState)saved.State);
    return ToChange(saved);
  }

  private static LearningChange ToChange(ChangeRow row) => new(
    row.Id,
    row.CaseSubjectId,
    row.ChangeType,
    row.Target,
    row.OldValue,
    row.NewValue,
    (LearningChangeState)row.State,
    (ChangeApprover)row.ApprovedBy,
    row.TestResult,
    UtcTimestamp.Parse(row.CreatedAt),
    UtcTimestamp.Parse(row.UpdatedAt));

  [Table(TableName)]
  private sealed class ChangeRow
  {
    [PrimaryKey, Column("id")] public string Id { get; set; } = string.Empty;
    [Indexed(Name = CaseIndexName), Column("case_subject_id")] public string CaseSubjectId { get; set; } = string.Empty;
    [Column("change_type")] public int ChangeType { get; set; }
    [Column("target")] public string Target { get; set; } = string.Empty;
    [Column("old_value")] public string? OldValue { get; set; }
    [Column("new_value")] public string? NewValue { get; set; }
    [Indexed(Name = StateIndexName), Column("state")] public int State { get; set; }
    [Column("approved_by")] public int ApprovedBy { get; set; }
    [Column("test_result")] public string? TestResult { get; set; }
    [Column("created_at")] public string CreatedAt { get; set; } = string.Empty;
    [Column("updated_at")] public string UpdatedAt { get; set; } = string.Empty;
  }
}
