namespace CodeSoupCafe.Maui.Drawing.Models
{
  using SkiaSharp;

  public class TouchManipulationInfo
  {
    public SKPoint PreviousPoint { set; get; }

    public SKPoint NewPoint { set; get; }
  }
}