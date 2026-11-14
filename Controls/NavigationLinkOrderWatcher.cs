namespace CodeSoupCafe.Maui.Controls;

using System.ComponentModel;

/// <summary>Watches links for pin changes. Any number of pin changes ask for one rebuild, on the UI thread.</summary>
public sealed class NavigationLinkOrderWatcher(Action rebuild, Func<IDispatcher?> dispatcher)
{
  private readonly HashSet<NavigationLink> links = [];
  private bool rebuildPending;

  public bool IsWatching => links.Count > 0;

  /// <summary>Watches each link once, in place of the links watched before.</summary>
  public void Watch(IEnumerable<NavigationLink>? items)
  {
    Unwatch();
    foreach (var link in items ?? [])
    {
      if (links.Add(link))
      {
        link.PropertyChanged += OnLinkPropertyChanged;
      }
    }
  }

  public void Unwatch()
  {
    foreach (var link in links)
    {
      link.PropertyChanged -= OnLinkPropertyChanged;
    }

    links.Clear();
  }

  // IsPinned and PinOrder change one after the other, so the rebuild waits for the UI thread and takes both.
  private void OnLinkPropertyChanged(object? sender, PropertyChangedEventArgs e)
  {
    if (!NavigationMenuOrder.ChangesOrder(e.PropertyName) || rebuildPending)
    {
      return;
    }

    if (dispatcher() is not { } uiDispatcher)
    {
      rebuild();
      return;
    }

    rebuildPending = true;
    uiDispatcher.Dispatch(() =>
    {
      rebuildPending = false;
      rebuild();
    });
  }
}
