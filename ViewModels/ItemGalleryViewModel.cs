namespace CodeSoupCafe.Maui.ViewModels;

using CommunityToolkit.Mvvm.Input;
using CodeSoupCafe.Maui.Collections;
using CodeSoupCafe.Maui.Infrastructure;
using CodeSoupCafe.Maui.Infrastructure.Extensions;
using CodeSoupCafe.Maui.Infrastructure.Messaging;
using CodeSoupCafe.Maui.Models;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using ReactiveUI.Primitives;
using System.Windows.Input;

public class ItemGalleryViewModel : NotifyPropertyChanged, IDisposable
{
  private bool isGridMode = true;
  private bool isSortVisible;
  private bool isSearchVisible;
  private string searchText = string.Empty;
  private bool isLoading;
  private bool isRefreshing;
  private bool isEmptyItems;
  private SortProperty sortProperty = SortProperty.DateUpdated;
  private SortOrder sortOrder = SortOrder.Descending;
  private object? selectedItem;

  private IEnumerable<ISortable>? sourceCollection;
  private IDisposable? refreshFromScroll;
  private IDisposable? refreshImagesFromScroll;
  private double lastScrollValue;
  private readonly int scrollAllowUpdateRange = 120;

  public const string FastScrollDayFormat = "MMM d, yyyy";

  public ObservableRangeCollection<ISortable> Items { get; } = new(new KeyEqualityComparer<ISortable, Guid>(item => item.Id));

  /// <summary>One fast scroll bubble key per row of Items, in the same order.</summary>
  public SortedKeyIndex FastScrollIndex { get; private set; } = SortedKeyIndex.Empty;

  public List<string> SortOrders { get; } = ["Ascending", "Descending"];
  public List<string> SortProperties { get; } = ["DateCreated", "DateUpdated", "Title"];

  public ItemGalleryViewModel()
  {
    ToggleViewCommand = new RelayCommand(ToggleView);
    ShowHideSortPanelCommand = new RelayCommand(ShowHideSortPanel);
    ShowHideSearchPanelCommand = new RelayCommand(ShowHideSearchPanel);
    ClearSearchPanelCommand = new RelayCommand(ClearSearchPanel);
    RefreshCommand = new RelayCommand(Refresh);
  }

  public bool IsGridMode
  {
    get => isGridMode;
    set => SetProperty(ref isGridMode, value);
  }

  public bool IsSortVisible
  {
    get => isSortVisible;
    set
    {
      if (SetProperty(ref isSortVisible, value) && value)
      {
        IsSearchVisible = false;
      }
    }
  }

  public bool IsSearchVisible
  {
    get => isSearchVisible;
    set
    {
      if (SetProperty(ref isSearchVisible, value) && value)
      {
        IsSortVisible = false;
      }
    }
  }

  public string SearchText
  {
    get => searchText;
    set
    {
      if (SetProperty(ref searchText, value))
      {
        FilterItems();
      }
    }
  }

  public bool IsLoading
  {
    get => isLoading;
    set => SetProperty(ref isLoading, value);
  }

  public bool IsRefreshing
  {
    get => isRefreshing;
    set => SetProperty(ref isRefreshing, value);
  }

  public bool IsEmptyItems
  {
    get => isEmptyItems;
    set => SetProperty(ref isEmptyItems, value);
  }

  public SortProperty SortPropertyValue
  {
    get => sortProperty;
    set
    {
      if (SetProperty(ref sortProperty, value))
      {
        SortItems();
      }
    }
  }

  public SortOrder SortOrderValue
  {
    get => sortOrder;
    set
    {
      if (SetProperty(ref sortOrder, value))
      {
        SortItems();
      }
    }
  }

  public string SortPropertyString
  {
    get => sortProperty.ToString();
    set
    {
      if (Enum.TryParse<SortProperty>(value, out var parsed))
      {
        SortPropertyValue = parsed;
      }
    }
  }

  public string SortOrderString
  {
    get => sortOrder.ToString();
    set
    {
      if (Enum.TryParse<SortOrder>(value, out var parsed))
      {
        SortOrderValue = parsed;
      }
    }
  }

  public object? SelectedItem
  {
    get => selectedItem;
    set
    {
      if (SetProperty(ref selectedItem, value) && value is ISortable item)
      {
        OnItemSelected(item);
      }
    }
  }

  public ICommand ToggleViewCommand { get; }
  public ICommand ShowHideSortPanelCommand { get; }
  public ICommand ShowHideSearchPanelCommand { get; }
  public ICommand ClearSearchPanelCommand { get; }
  public ICommand RefreshCommand { get; }

  public event EventHandler<ItemSelectedEventArgs>? ItemSelected;

  public void SetItemsSource(IEnumerable<ISortable> items)
  {

    if (sourceCollection is INotifyCollectionChanged oldNotify)
    {
      oldNotify.CollectionChanged -= OnSourceCollectionChanged;
    }

    sourceCollection = items;

    if (sourceCollection is INotifyCollectionChanged newNotify)
    {
      newNotify.CollectionChanged += OnSourceCollectionChanged;
    }

    FilterItems();
  }

  private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
  {
    FilterItems();
  }

  private void ToggleView()
  {
    IsGridMode = !IsGridMode;
  }

  private void ShowHideSortPanel()
  {
    IsSortVisible = !IsSortVisible;
  }

  private void ShowHideSearchPanel()
  {
    IsSearchVisible = !IsSearchVisible;
  }

  private void ClearSearchPanel()
  {
    SearchText = string.Empty;
    IsSearchVisible = false;
  }

  private void Refresh()
  {
    FilterItems();
  }

  private void OnItemSelected(ISortable item)
  {
    ItemSelected?.Invoke(this, new ItemSelectedEventArgs(item));
  }

  private void FilterItems()
  {
    var source = sourceCollection?.ToList() ?? new List<ISortable>();
    var filtered = source;

    if (!string.IsNullOrWhiteSpace(SearchText))
    {
      filtered = filtered.Where(c => c.Title.Contains(SearchText, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    SortItems(filtered);
  }

  private void SortItems(List<ISortable>? inputList = null)
  {
    var list = inputList ?? new List<ISortable>(Items);

    // One arm per sort gives the sort key and the fast scroll bubble key, so the two never drift apart.
    (Func<ISortable, object> sortKey, Func<ISortable, string> bubbleKey) = SortPropertyValue switch
    {
      SortProperty.Title => ((Func<ISortable, object>)(x => x.Title), (Func<ISortable, string>)(x => SortedKeyIndex.LetterOf(x.Title))),
      SortProperty.DateCreated => (x => x.DateCreated, x => DayOf(x.DateCreated)),
      _ => (x => x.DateUpdated, x => DayOf(x.DateUpdated))
    };

    var sorted = SortOrderValue == SortOrder.Descending
        ? list.OrderByDescending(sortKey).ToList()
        : list.OrderBy(sortKey).ToList();

    // The index is set first, so a list that scrolls on the replace reads the new keys.
    FastScrollIndex = new SortedKeyIndex(sorted.Select(bubbleKey));
    Items.ReplaceRange(sorted);

    IsEmptyItems = Items.Count == 0;
  }

  private static string DayOf(DateTimeOffset date) => date.ToLocalTime().ToString(FastScrollDayFormat, CultureInfo.CurrentCulture);

  public void ItemsView_Scrolled(object sender, ItemsViewScrolledEventArgs e)
  {
    refreshImagesFromScroll?.Dispose();
    refreshImagesFromScroll = null;

    var tempAction = new Action<RxVoid>((x) =>
    {
      if (lastScrollValue == e.VerticalDelta)
        _ = GlobalBroadcaster.Broadcast(AppMessageStateType.ImageLoadingState, new ImageLoadingState(ImageLoadingType.ForceRedraw));
    });
    refreshImagesFromScroll = tempAction.Debounce(TimeSpan.FromMilliseconds(440));

    lastScrollValue = e.VerticalDelta;

    if (e.VerticalDelta < -scrollAllowUpdateRange ||
        e.VerticalDelta > scrollAllowUpdateRange)
    {
      refreshFromScroll?.Dispose();
      refreshFromScroll = null;

      var tempAction2 = new Action<RxVoid>((x) =>
      {
        if (refreshFromScroll == null)
          return;
      });
      refreshFromScroll = tempAction2.Debounce(TimeSpan.FromMilliseconds(220));
    }
  }

  public void Dispose()
  {
    if (sourceCollection is INotifyCollectionChanged notify)
    {
      notify.CollectionChanged -= OnSourceCollectionChanged;
    }
    refreshFromScroll?.Dispose();
    refreshImagesFromScroll?.Dispose();
  }
}

public class ItemSelectedEventArgs : EventArgs
{
  public ItemSelectedEventArgs(ISortable item)
  {
    Item = item;
  }

  public ISortable Item { get; }
}