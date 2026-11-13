namespace CodeSoupCafe.Maui.Infrastructure.Views.Navigation
{
  using CodeSoupCafe.Maui.Infrastructure.Extensions;
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.ApplicationModel;
using global::Microsoft.Maui.Graphics;
  using System.Runtime.CompilerServices;

  public class HidableToolbarItem : ToolbarItem
  {
    public static readonly BindableProperty IconImageSourceLateBindProperty = BindableProperty.Create(nameof(IconImageSourceLateBind), typeof(ImageSource), typeof(HidableToolbarItem));

    public static readonly BindableProperty IsVisibleProperty = BindableProperty.Create(nameof(IsVisible), typeof(bool), typeof(HidableToolbarItem), true, propertyChanged: OnIsVisibleChanged);

    public static readonly BindableProperty TextLateBindProperty = BindableProperty.Create(nameof(TextLateBind), typeof(string), typeof(HidableToolbarItem));

    public HidableToolbarItem()
    {
      UpdateLateBindProperty(nameof(IconImageSourceLateBind));
      UpdateLateBindProperty(nameof(TextLateBind));

      IconImageSource = null;
      Text = null;
    }

    public ImageSource IconImageSourceLateBind
    {
      get => (ImageSource)GetValue(IconImageSourceLateBindProperty);
      set => SetValue(IconImageSourceLateBindProperty, value);
    }

    public bool IsVisible
    {
      get => (bool)GetValue(IsVisibleProperty);
      set => SetValue(IsVisibleProperty, value);
    }

    public string TextLateBind
    {
      get => (string)GetValue(TextLateBindProperty);
      set => SetValue(TextLateBindProperty, value);
    }

    // MAUI clears Parent and the inherited BindingContext when an item is removed from ToolbarItems,
    // so the owning page is kept here and its BindingContext is mirrored explicitly while hidden.
    private Page? ownerPage;

    protected override void OnParentSet()
    {
      base.OnParentSet();

      if (ownerPage == null && Parent is Page page)
      {
        ownerPage = page;
        ownerPage.BindingContextChanged += OwnerPage_BindingContextChanged;
        BindingContext = ownerPage.BindingContext;
      }

      SetItemState(this, IsVisible);
    }

    private void OwnerPage_BindingContextChanged(object? sender, System.EventArgs e)
    {
      BindingContext = ownerPage?.BindingContext;
    }

    protected override void OnPropertyChanged([CallerMemberName] string propertyName = null)
    {
      base.OnPropertyChanged(propertyName);

      UpdateLateBindProperty(propertyName);
    }

    private static void OnIsVisibleChanged(BindableObject bindable, object oldvalue, object newvalue)
    {
      if (bindable is HidableToolbarItem item && newvalue is bool newState)
        SetItemState(item, newState);
    }

    private static void SetItemState(HidableToolbarItem item, bool isVisible)
    {
      if (item.ownerPage == null)
      {
        return;
      }

      var toolbarItems = item.ownerPage.ToolbarItems;

      if (isVisible)
      {
        MainThread.BeginInvokeOnMainThread(() =>
        {
          item.ShowHideUIControls(true);

          if (!toolbarItems.Contains(item))
          {
            toolbarItems.Add(item);
          }
        });
      }
      else
      {
        MainThread.BeginInvokeOnMainThread(() =>
        {
          item.ShowHideUIControls(false);

          if (toolbarItems.Contains(item))
          {
            toolbarItems.Remove(item);
          }
        });
      }
    }

    private void ShowHideUIControls(bool isVisible)
    {
      IconImageSource = isVisible ? IconImageSourceLateBind : null;
      Text = isVisible ? TextLateBind : string.Empty;
    }

    private void UpdateLateBindProperty(string propertyName)
    {
      switch (propertyName)
      {
        case nameof(IconImageSource):
          IconImageSourceLateBind = IconImageSourceLateBind.GetValueOrDefault(IconImageSource);
          break;

        case nameof(Text):
          TextLateBind = TextLateBind.GetValueOrDefault(Text);
          break;
      }
    }
  }
}