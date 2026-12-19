namespace CodeSoupCafe.Learning;

/// <summary>Where a change is in the fix flow.</summary>
public enum LearningChangeState
{
  Proposed = 0,
  Approved = 1,
  Rejected = 2,
  Undone = 3,
}

/// <summary>Who approved a change.</summary>
public enum ChangeApprover
{
  None = 0,
  User = 1,
  Automatic = 2,
}

/// <summary>One edit that a case led to, with its old value. The host owns the change types and the meaning of the values. Times are UTC.</summary>
/// <param name="ChangeType">The number of the host's own change type.</param>
/// <param name="TestResult">The host's record of the test that the change went through, or null.</param>
public sealed record LearningChange(
  string Id,
  string CaseSubjectId,
  int ChangeType,
  string Target,
  string? OldValue,
  string? NewValue,
  LearningChangeState State,
  ChangeApprover ApprovedBy,
  string? TestResult,
  DateTime CreatedAt,
  DateTime UpdatedAt);
