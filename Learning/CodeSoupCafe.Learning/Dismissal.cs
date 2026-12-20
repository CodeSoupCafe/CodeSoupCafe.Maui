namespace CodeSoupCafe.Learning;

/// <summary>Why the user took a subject off the list of work to fix.</summary>
public enum DismissalReason
{
  WontFix = 1,
  WorksNow = 2,
}

/// <summary>A subject that the user took off the list. Times are UTC.</summary>
public sealed record Dismissal(string SubjectId, DismissalReason Reason, DateTime DismissedAt);
