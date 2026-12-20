namespace CodeSoupCafe.Learning;

/// <summary>The subjects that the user took off the list of work to fix. There is no delete: a restore keeps the row and marks it.</summary>
public interface IDismissalRepository
{
  /// <summary>Takes the subjects off the list, all in one transaction. A subject that is off the list already gets the new reason.</summary>
  Task DismissAsync(IReadOnlyCollection<string> subjectIds, DismissalReason reason, CancellationToken cancellationToken = default);

  /// <summary>Puts a subject back on the list. A subject that is on the list stays as it is.</summary>
  Task RestoreAsync(string subjectId, CancellationToken cancellationToken = default);

  /// <summary>The dismissal of a subject, or null while it is on the list.</summary>
  Task<Dismissal?> GetAsync(string subjectId, CancellationToken cancellationToken = default);

  /// <summary>The ids of every subject that is off the list now.</summary>
  Task<IReadOnlyList<string>> GetDismissedIdsAsync(CancellationToken cancellationToken = default);
}
