namespace CodeSoupCafe.Learning;

/// <summary>The user's own words about one piece of agent work, such as a failed answer. Times are UTC.</summary>
public sealed record FeedbackNote(string SubjectId, string Note, DateTime CreatedAt, DateTime UpdatedAt);
