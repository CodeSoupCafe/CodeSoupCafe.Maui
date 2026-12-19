namespace CodeSoupCafe.Learning;

/// <summary>One case for each subject. There is no delete: a case is user data.</summary>
public interface ILearningCaseRepository
{
  /// <summary>Inserts the case of a subject, or replaces its question and expected target. The case is open after the save.</summary>
  Task<LearningCase> SaveAsync(string subjectId, string question, ExpectedTargetType expectedType, string expectedName, CancellationToken cancellationToken = default);

  Task<LearningCase?> GetAsync(string subjectId, CancellationToken cancellationToken = default);

  /// <summary>The cases of the given subjects, by subject id. A subject with no case is not in the result.</summary>
  Task<IReadOnlyDictionary<string, LearningCase>> GetManyAsync(IReadOnlyCollection<string> subjectIds, CancellationToken cancellationToken = default);

  /// <summary>Every case in one state, oldest first.</summary>
  Task<IReadOnlyList<LearningCase>> GetByStateAsync(LearningCaseState state, CancellationToken cancellationToken = default);

  /// <summary>Sets the state of a case. Returns null when the subject has no case.</summary>
  Task<LearningCase?> SetStateAsync(string subjectId, LearningCaseState state, CancellationToken cancellationToken = default);
}
