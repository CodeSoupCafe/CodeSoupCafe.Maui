namespace CodeSoupCafe.Learning;

/// <summary>What must run for the question of a case.</summary>
public enum ExpectedTargetType
{
  Tool = 0,
  Agent = 1,
}

/// <summary>Where a case is in the fix flow.</summary>
public enum LearningCaseState
{
  Open = 0,
  Fixed = 1,
  NoChange = 2,
  PassesNow = 3,
  CouldNotRepeat = 4,
}

/// <summary>A stored question with the tool or agent that must run for it. The host names the subject; the library knows nothing about chat. Times are UTC.</summary>
public sealed record LearningCase(
  string SubjectId,
  string Question,
  ExpectedTargetType ExpectedType,
  string ExpectedName,
  LearningCaseState State,
  DateTime CreatedAt,
  DateTime UpdatedAt);
