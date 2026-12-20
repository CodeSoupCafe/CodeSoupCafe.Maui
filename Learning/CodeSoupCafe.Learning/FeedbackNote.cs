namespace CodeSoupCafe.Learning;

/// <summary>The user's own words about one piece of agent work, such as a failed answer. Times are UTC.</summary>
/// <param name="Note">The words of the user. It can be empty when the note has a category.</param>
/// <param name="Category">What went wrong, as a value of the host's own list. Null when the user picked none.</param>
public sealed record FeedbackNote(string SubjectId, string Note, DateTime CreatedAt, DateTime UpdatedAt, int? Category = null);
