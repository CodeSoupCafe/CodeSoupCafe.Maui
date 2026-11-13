namespace CodeSoupCafe.Maui.Drawing.Commands
{
  using SkiaSharp;

  public class ZoomCanvasCommand
  {
    public ZoomCanvasCommand(SKPoint point, float width, float height)
    {
      Point = point;
      Width = width;
      Height = height;
    }

    public ZoomCanvasCommand(SKRect bounds)
    {
      Point = new SKPoint(bounds.MidX, bounds.MidY);
      Width = bounds.Width;
      Height = bounds.Height;
    }

    public SKRect Bounds => SKRect.Create(Point.X - (Width / 2f), Point.Y - (Height / 2f), Width, Height);
    public float Height { get; set; }
    public SKPoint Point { get; set; }
    public float Width { get; set; }
    public static ZoomCanvasCommand Reset => new ZoomCanvasCommand(SKPoint.Empty, 0, 0);
  }
}
