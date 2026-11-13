using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CodeSoupCafe.Maui.Infrastructure.Extensions
{
  public static class ObservableExtensions
  {
    public static void Sort<T>(this ObservableCollection<T> collection, IComparer<T> comparison)
    {
      if (collection.Count == 0)
        return;

      var sortableList = new List<T>(collection);
      sortableList.Sort(comparison);

      for (var newIndex = 0; newIndex < sortableList.Count; newIndex++)
        if (collection.IndexOf(sortableList[newIndex]) is int oldIndex &&
          oldIndex != newIndex)
          collection.Move(oldIndex, newIndex);
    }
  }
}
