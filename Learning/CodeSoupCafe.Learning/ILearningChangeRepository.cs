namespace CodeSoupCafe.Learning;

/// <summary>The changes of the cases. There is no delete: an undo and a reject are states.</summary>
public interface ILearningChangeRepository
{
  /// <summary>Stores a proposed change of a case.</summary>
  Task<LearningChange> AddAsync(
    string caseSubjectId,
    int changeType,
    string target,
    string? oldValue,
    string? newValue,
    string? testResult,
    CancellationToken cancellationToken = default);

  Task<LearningChange?> GetAsync(string changeId, CancellationToken cancellationToken = default);

  /// <summary>The changes of one case, newest first.</summary>
  Task<IReadOnlyList<LearningChange>> GetForCaseAsync(string caseSubjectId, CancellationToken cancellationToken = default);

  /// <summary>Every change in one state, newest first.</summary>
  Task<IReadOnlyList<LearningChange>> GetByStateAsync(LearningChangeState state, CancellationToken cancellationToken = default);

  /// <summary>Marks a change approved and stores who approved it. Returns null when the change does not exist.</summary>
  Task<LearningChange?> ApproveAsync(string changeId, ChangeApprover approvedBy, CancellationToken cancellationToken = default);

  /// <summary>Sets the state of a change. Who approved it stays. Returns null when the change does not exist.</summary>
  Task<LearningChange?> SetStateAsync(string changeId, LearningChangeState state, CancellationToken cancellationToken = default);

  /// <summary>Replaces the values and the test record of a proposed change with what the host wrote. Its state stays. Returns null when the change does not exist or is not proposed, because an undo reads the values of an approved change.</summary>
  Task<LearningChange?> SetValuesAsync(string changeId, string? oldValue, string? newValue, string? testResult, CancellationToken cancellationToken = default);
}
