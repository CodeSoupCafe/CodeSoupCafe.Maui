namespace CodeSoupCafe.MoreMenu.Views.Navigation
{
  using AsyncAwaitBestPractices.MVVM;
  using CodeSoupCafe.MoreMenu.Views.Selectors;
  using CodeSoupCafe.MoreMenu.Views.Navigation.Models;
  using System;
  using System.Collections.Generic;
  using System.Diagnostics;
  using System.Linq;
  using System.Threading.Tasks;
  using Microsoft.Maui.ApplicationModel;
  using Microsoft.Maui.Devices;
  using Microsoft.Maui.Controls;

  public interface IMoreMenuView
  {
    DynamicTemplateData SelectedItem { get; }
    Command<IEnumerable<DynamicTemplateData>> SetMenuItems { get; }
    int RowHeight { get; set; }
    IAsyncCommand<Point> SetPositionByPoint { get; }
    IAsyncCommand<bool> ToggleVisibility { get; }
  }

  public partial class MoreMenuNavigation : ContentView, IMoreMenuView, IDisposable
  {
    private bool isShowing;
    private Point? TrackingPoint { get; set; }

    public bool AnimationsEnabled
    {
      get => aimationsEnabled;
      set
      {
        aimationsEnabled = value;
        OnPropertyChanged(nameof(AnimationsEnabled));
      }
    }

    public MoreMenuNavigation()
    {
      BindingContext = this;

      InitializeComponent();

      MenuElement = this;
    }

    public Command<IEnumerable<DynamicTemplateData>> SetMenuItems =>
      new Command<IEnumerable<DynamicTemplateData>>(menuItems =>
      {
        if (menuItems == null || !menuItems.Any())
          return;

        if (MenuItems == null ||
          !menuItems.SequenceEqual(MenuItems))
        {
          MenuItems = menuItems;
          RowHeight = 52;
          MenuWidth = 200;

          ResizeElementHeight();

          return;
        }
        else
        {
          TrackingPoint = null;
          MenuItems = null;
        }
      });

    public IAsyncCommand<Point> SetPositionByPoint =>
      new AsyncCommand<Point>(async point =>
      {
        TrackingPoint = new Point(Math.Round(point.X), Math.Round(point.Y));

        await ShowMenu();
      });

    public IAsyncCommand<bool> ToggleVisibility =>
      new AsyncCommand<bool>(async state =>
      {
        TrackingPoint = state ? TrackingPoint : null;

        await SetVisibility(state);
      });

    private VisualElement MenuElement { get; set; }

    #region Bindables

    public static readonly BindableProperty MenuItemsProperty = BindableProperty.Create(
      nameof(MenuItems), typeof(IEnumerable<DynamicTemplateData>), typeof(MoreMenuNavigation));

    public static readonly BindableProperty SelectedItemProperty = BindableProperty.Create(
      nameof(SelectedItem), typeof(DynamicTemplateData), typeof(MoreMenuNavigation));

    private double menuHeight;

    private int rowHeight = 55;
    private double menuWidth = 200d;

    public double MenuHeight
    {
      get => menuHeight;
      set
      {
        menuHeight = value;
        OnPropertyChanged(nameof(MenuHeight));
      }
    }

    public int RowHeight
    {
      get => rowHeight;
      set
      {
        rowHeight = value;
        ResizeElementHeight(rowHeight);
        OnPropertyChanged(nameof(RowHeight));
      }
    }

    public IEnumerable<DynamicTemplateData>? MenuItems
    {
      get => (IEnumerable<DynamicTemplateData>)GetValue(MenuItemsProperty);
      set => SetValue(MenuItemsProperty, value);
    }

    public double MenuWidth
    {
      get => menuWidth;
      set
      {
        menuWidth = value;
        OnPropertyChanged(nameof(MenuWidth));
      }
    }

    public DynamicTemplateData SelectedItem
    {
      get => (DynamicTemplateData)GetValue(SelectedItemProperty);
      set => SetValue(SelectedItemProperty, value);
    }

    #endregion Bindables

    public async void MoreItems_ItemSelected(object sender, SelectedItemChangedEventArgs e)
    {
      if (e.SelectedItem is DynamicTemplateData navItem)
      {
        SelectedItem = navItem;

        if (navItem.Value is NavigationLink navLink)
          navLink.Command?.Execute(navLink.CommandParameter);
      }

      MoreMenuList.SelectedItem = null;

      await SetVisibility(false);
    }

    public virtual void OnAppearing()
    {
      MainThread.BeginInvokeOnMainThread(() => _ = Subscribe());
    }

    public virtual void OnDisappearing()
    {
      MainThread.BeginInvokeOnMainThread(() => _ = Unsubscribe());
    }

    protected virtual async void Dispose(bool disposing)
    {
      await Unsubscribe();
    }

    public void Dispose()
    {
      Dispose(true);
      GC.SuppressFinalize(this);
    }

    private Point pointResult;
    private bool aimationsEnabled;

    public async Task CalculateAnchorPoint()
    {
      try
      {
        var screenWidth = Application.Current.MainPage.Width;
        var screenHeight = Application.Current.MainPage.Height;

        if (!TrackingPoint.HasValue)
          TrackingPoint = new Point(Math.Floor(screenWidth), Math.Floor(screenHeight));

        pointResult = TrackingPoint.Value;

        var padding = 20;
        var maxWidth = Math.Floor(screenWidth - MenuWidth);
        var maxHeight = Math.Floor(screenHeight - MenuHeight);

        if (pointResult.X.IsInRange(maxWidth - padding, maxWidth + padding) ||
          pointResult.X.IsInRange(maxHeight - padding, maxHeight + padding))
          pointResult = new Point(Math.Floor(Math.Max(screenWidth, screenHeight)), pointResult.Y);

        if (pointResult.Y.IsInRange(maxWidth - padding, maxWidth + padding) ||
          pointResult.Y.IsInRange(maxHeight - padding, maxHeight + padding))
          pointResult = new Point(pointResult.X, Math.Floor(Math.Max(screenWidth, screenHeight)));

        var isOffScreenRight = pointResult.X + MenuWidth > screenWidth;
        var isOffScreenBottom = pointResult.Y + MenuHeight > screenHeight;

        var xPosition = isOffScreenRight
            ? screenWidth - MenuWidth
            : pointResult.X;

        var yPosition = isOffScreenBottom
            ? screenHeight - MenuHeight
            : pointResult.Y;

        var newPoint = new Point(Math.Floor(xPosition), Math.Floor(yPosition));

        await ChangeMenuPosition(newPoint);
      }
      catch (Exception ex)
      {
        Debug.WriteLine(ex);
      }
    }

    private async Task ChangeMenuPosition(Point positionPoint) => await MenuElement.TranslateTo(positionPoint.X, positionPoint.Y, 1);

    private async Task ClearMenu()
    {
      MenuElement = this;
      MoreMenuList.SelectedItem = null;
      TrackingPoint = null;
      MenuItems = new List<DynamicTemplateData>();

      await ChangeMenuPosition(new Point(-1000, -1000));
    }

    private void ResizeElementHeight(int? overrideHeight = null)
    {
      if (MenuItems == null || !MenuItems.Any())
        return;

      var customHeight = MenuItems.Count() * (overrideHeight ?? MoreMenuList.RowHeight) + 2;
      var screenHeight = DeviceDisplay.MainDisplayInfo.Height / DeviceDisplay.MainDisplayInfo.Density;

      MenuHeight = customHeight < screenHeight
          ? customHeight
          : screenHeight;
    }

    private async Task SetVisibility(bool isVisible)
    {
      if (isVisible && MenuItems != null && MenuItems.Any())
      {
        await CalculateAnchorPoint();

        if (!isShowing)
        {
          isShowing = true;

          if (!AnimationsEnabled)
          {
            MenuContainer.Opacity = 1;

            return;
          }

          var taskArray = new[] {
            MenuContainer.FadeTo(1, 340, Easing.CubicOut),
            MenuContainer.ScaleTo(1, 340, Easing.CubicOut)
          };

          await Task.WhenAll(taskArray);
        }
      }
      else if (isShowing)
      {
        isShowing = false;

        if (!AnimationsEnabled)
        {
          MenuContainer.Opacity = 0;

          return;
        }

        var taskArray = new[] {
          MenuContainer.FadeTo(0, 240, Easing.CubicIn),
          MenuContainer.ScaleTo(0.92, 240, Easing.CubicIn)
        };

        await Task.WhenAll(taskArray);
        await ClearMenu();
      }
    }

    private async Task ShowMenu()
    {
      if (!TrackingPoint.HasValue)
      {
        await SetVisibility(false);

        return;
      }

      await SetVisibility(true);
    }

    private async Task Subscribe()
    {
      try
      {
        await ClearMenu();
      }
      catch (Exception ex)
      {
        Debug.WriteLine(ex);
      }
    }

    private async Task Unsubscribe()
    {
      await ClearMenu();
    }
  }
}