namespace CodeSoupCafe.MoreMenu.Views.Navigation.Cells
{
  using Xamarin.Forms;

  public class SliderViewCell : ViewCell
  {
    public SliderViewCell()
    {
      View = new ContentView { Content = new Slider() };
    }
  }
}