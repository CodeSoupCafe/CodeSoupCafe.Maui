namespace CodeSoupCafe.Maui.Drawing.Models
{
  using SkiaSharp;
  using System.Linq;

  public class ZoomToFitIconState
  {
    public ZoomToFitIconState(SKMatrix matrix)
    {
      Matrix = matrix;
    }

    public SKMatrix Matrix { get; set; }

    public bool IsIdentity => Matrix.Values.SequenceEqual(SKMatrix.CreateIdentity().Values);
  }
}