namespace CodeSoupCafe.Maui.UI.MoreMenu
{
  public partial class AppActions
  {
    public class SetMoreMenuVisibility
    {
      public SetMoreMenuVisibility(bool isVisible = false)
      {
        IsVisible = isVisible;
      }

      public bool IsVisible { get; set; }
    }
  }
}