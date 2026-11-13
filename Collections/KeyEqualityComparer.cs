namespace CodeSoupCafe.Maui.Collections;

/// <summary>Compares items by a key, such as a row id, so a new instance of the same row counts as equal.</summary>
public sealed class KeyEqualityComparer<T, TKey>(Func<T, TKey> keySelector) : IEqualityComparer<T>
  where TKey : notnull
{
  public bool Equals(T? left, T? right)
  {
    if (left is null || right is null)
    {
      return left is null && right is null;
    }

    return EqualityComparer<TKey>.Default.Equals(keySelector(left), keySelector(right));
  }

  public int GetHashCode(T item) => item is null ? 0 : keySelector(item).GetHashCode();
}
