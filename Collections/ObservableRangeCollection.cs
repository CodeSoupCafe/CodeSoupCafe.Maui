namespace CodeSoupCafe.Maui.Collections;

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

/// <summary>Sends keyed row notices instead of Reset, so a bound CollectionView keeps its rows. Items must be distinct under the comparer.</summary>
public class ObservableRangeCollection<T> : ObservableCollection<T>
{
  private const string IndexerName = "Item[]";
  private static readonly PropertyChangedEventArgs CountChangedArgs = new(nameof(Count));
  private static readonly PropertyChangedEventArgs IndexerChangedArgs = new(IndexerName);

  private readonly IEqualityComparer<T> comparer;

  public ObservableRangeCollection(IEqualityComparer<T>? comparer = null)
  {
    this.comparer = comparer ?? EqualityComparer<T>.Default;
  }

  /// <summary>Appends items with one Add notice that holds all of them.</summary>
  public void AddRange(IReadOnlyList<T> items)
  {
    ArgumentNullException.ThrowIfNull(items);
    if (items.Count == 0)
    {
      return;
    }

    CheckReentrancy();
    var startIndex = Items.Count;
    var added = new List<T>(items);
    foreach (var item in added)
    {
      Items.Add(item);
    }

    RaiseCountAndIndexerChanged();
    OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, added, startIndex));
  }

  /// <summary>Removes items with one Remove notice per contiguous run, from the end.</summary>
  public void RemoveRange(IReadOnlyList<T> items)
  {
    ArgumentNullException.ThrowIfNull(items);
    if (items.Count == 0)
    {
      return;
    }

    CheckReentrancy();
    var removeSet = new HashSet<T>(items, comparer);
    if (RemoveRuns(item => removeSet.Contains(item)))
    {
      RaiseCountAndIndexerChanged();
    }
  }

  /// <summary>Makes the contents equal the target by a diff: Remove, Move, Add, and Replace for an equal item that is a new instance. Reset only at the empty or disjoint edges.</summary>
  public void ReplaceRange(IReadOnlyList<T> target)
  {
    ArgumentNullException.ThrowIfNull(target);
    if (IsSameSequence(target))
    {
      return;
    }

    CheckReentrancy();
    if (Items.Count == 0 || target.Count == 0 || IsDisjoint(target))
    {
      ResetTo(target);
      return;
    }

    var targetSet = new HashSet<T>(target, comparer);
    if (targetSet.Count != target.Count)
    {
      throw new ArgumentException("The target holds two items with the same key.", nameof(target));
    }

    RemoveRuns(item => !targetSet.Contains(item));
    InsertAndMove(target);
    RaiseCountAndIndexerChanged();
  }

  private bool IsSameSequence(IReadOnlyList<T> target)
  {
    if (Items.Count != target.Count)
    {
      return false;
    }

    for (var i = 0; i < Items.Count; i++)
    {
      if (!comparer.Equals(Items[i], target[i]) || !IsSameInstance(Items[i], target[i]))
      {
        return false;
      }
    }

    return true;
  }

  // The comparer decides the row; this decides whether the held item is the target's own object, even when T overrides Equals.
  private static bool IsSameInstance(T held, T desired) =>
    typeof(T).IsValueType ? EqualityComparer<T>.Default.Equals(held, desired) : ReferenceEquals(held, desired);

  private bool IsDisjoint(IReadOnlyList<T> target)
  {
    var targetSet = new HashSet<T>(target, comparer);
    return !Items.Any(targetSet.Contains);
  }

  private void ResetTo(IReadOnlyList<T> target)
  {
    Items.Clear();
    foreach (var item in target)
    {
      Items.Add(item);
    }

    RaiseCountAndIndexerChanged();
    OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
  }

  // Walks from the end so a removed run never shifts the indexes still to visit.
  private bool RemoveRuns(Func<T, bool> shouldRemove)
  {
    var removedAny = false;
    var runEnd = -1;
    for (var i = Items.Count - 1; i >= -1; i--)
    {
      if (i >= 0 && shouldRemove(Items[i]))
      {
        if (runEnd < 0)
        {
          runEnd = i;
        }

        continue;
      }

      if (runEnd < 0)
      {
        continue;
      }

      RemoveRun(i + 1, runEnd - i);
      runEnd = -1;
      removedAny = true;
    }

    return removedAny;
  }

  private void RemoveRun(int startIndex, int count)
  {
    var removed = new List<T>(count);
    for (var i = startIndex; i < startIndex + count; i++)
    {
      removed.Add(Items[i]);
    }

    for (var i = startIndex + count - 1; i >= startIndex; i--)
    {
      Items.RemoveAt(i);
    }

    OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, removed, startIndex));
  }

  // New items at consecutive indexes go out as one Add; any other change sends the pending Add first.
  private void InsertAndMove(IReadOnlyList<T> target)
  {
    var pendingAdds = new List<T>();
    var pendingStart = 0;
    for (var i = 0; i < target.Count; i++)
    {
      var desired = target[i];
      if (i < Items.Count && comparer.Equals(Items[i], desired))
      {
        FlushAdds(pendingAdds, pendingStart);
        if (!IsSameInstance(Items[i], desired))
        {
          var heldItem = Items[i];
          Items[i] = desired;
          OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, desired, heldItem, i));
        }

        continue;
      }

      var existingIndex = IndexOfFrom(desired, i);
      if (existingIndex >= 0)
      {
        FlushAdds(pendingAdds, pendingStart);
        var movedItem = Items[existingIndex];
        Items.RemoveAt(existingIndex);
        Items.Insert(i, movedItem);
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, movedItem, i, existingIndex));
        // A moved row keeps its view, so a new instance also needs a Replace to rebind it.
        if (!IsSameInstance(movedItem, desired))
        {
          Items[i] = desired;
          OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, desired, movedItem, i));
        }

        continue;
      }

      if (pendingAdds.Count == 0)
      {
        pendingStart = i;
      }

      Items.Insert(i, desired);
      pendingAdds.Add(desired);
    }

    FlushAdds(pendingAdds, pendingStart);
  }

  private void FlushAdds(List<T> pendingAdds, int startIndex)
  {
    if (pendingAdds.Count == 0)
    {
      return;
    }

    OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, new List<T>(pendingAdds), startIndex));
    pendingAdds.Clear();
  }

  private int IndexOfFrom(T item, int startIndex)
  {
    for (var i = startIndex; i < Items.Count; i++)
    {
      if (comparer.Equals(Items[i], item))
      {
        return i;
      }
    }

    return -1;
  }

  private void RaiseCountAndIndexerChanged()
  {
    OnPropertyChanged(CountChangedArgs);
    OnPropertyChanged(IndexerChangedArgs);
  }
}
