namespace CodeSoupCafe.Learning;

/// <summary>One feedback note for each subject. The host names the subject; the library knows nothing about chat. There is no delete: a note is user data.</summary>
public interface IFeedbackNoteRepository
{
  /// <summary>Inserts the note of a subject, or replaces its text and category and sets its update time. The note can be empty only with a category.</summary>
  Task<FeedbackNote> SaveAsync(string subjectId, string note, int? category = null, CancellationToken cancellationToken = default);

  Task<FeedbackNote?> GetAsync(string subjectId, CancellationToken cancellationToken = default);

  /// <summary>The notes of the given subjects, by subject id. A subject with no note is not in the result.</summary>
  Task<IReadOnlyDictionary<string, FeedbackNote>> GetManyAsync(IReadOnlyCollection<string> subjectIds, CancellationToken cancellationToken = default);
}
