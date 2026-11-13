namespace CodeSoupCafe.Maui.UI.MoreMenu.Cells
{
  using CodeSoupCafe.Maui.Infrastructure.Views.Types;
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;
  using global::Microsoft.Maui.Controls.Xaml;

  [XamlCompilation(XamlCompilationOptions.Compile)]
  public partial class SliderViewCell : ViewCell
  {
    public SliderViewCell()
    {
      InitializeComponent();
    }

    protected override void OnBindingContextChanged()
    {
      base.OnBindingContextChanged();

      if (BindingContext is ISliderValue sliderValue)
      {
        SliderBar.Maximum = sliderValue.SliderMaximum;
        SliderEntry.MaxLength = sliderValue.SliderMaximum.ToString().Length;
      }
    }
  }
}