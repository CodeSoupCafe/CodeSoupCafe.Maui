namespace CodeSoupCafe.Maui.UI.MoreMenu
{
  using CodeSoupCafe.Maui.UI.MoreMenu.Cells;
  using CodeSoupCafe.Maui.Infrastructure.Views.Selectors;
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;

  public class MoreMenuDataTemplates : DataTemplateSelector
  {
    private readonly DataTemplate navigationIcon;
    private readonly DataTemplate sliderView;
    private readonly DataTemplate emptyPaddingViewCell;

    public MoreMenuDataTemplates()
    {
      navigationIcon = new DataTemplate(typeof(NavigationIconViewCell));
      sliderView = new DataTemplate(typeof(SliderViewCell));
      emptyPaddingViewCell = new DataTemplate(typeof(ContentView));
    }

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
    {
      return item is DynamicTemplateData mediaTemplateItem
          ? mediaTemplateItem.Key switch
          {
            nameof(NavigationIconViewCell) => navigationIcon,
            nameof(SliderViewCell) => sliderView,
            _ => emptyPaddingViewCell,
          }
          : emptyPaddingViewCell;
    }
  }
}