namespace CodeSoupCafe.Maui.Drawing.Commands
{
  using SkiaSharp;

  public class SetCrossHairCommand
  {
    public SKPoint Point { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public SKRect Bounds => SKRect.Create(Point.X - (Width / 2f), Point.Y - (Height / 2f), Width, Height);

    public SetCrossHairCommand(SKPoint point, int width, int height)
    {
      Point = point;
      Width = width;
      Height = height;
    }

    public SetCrossHairCommand()
    {
    }
  }
}