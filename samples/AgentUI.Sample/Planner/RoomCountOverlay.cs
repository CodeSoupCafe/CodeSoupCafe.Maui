namespace AgentUI.Sample.Planner;

using CodeSoupCafe.Maui.Graphics.Vector;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using SkiaSharp;

/// <summary>Draws the number of open tasks in the bottom right corner of each room, clear of its name. The badge keeps its size at every zoom.</summary>
public sealed partial class RoomCountOverlay : ReactiveObject, IVectorOverlay
{
  private const float Radius = 13;
  private const float Inset = 22;
  private const float TextSize = 14;

  private static readonly SKColor BadgeColor = new(0xD3, 0x2F, 0x2F);

  [Reactive]
  private IReadOnlyDictionary<string, int> counts = new Dictionary<string, int>();

  public void Draw(SKCanvas canvas, VectorDrawContext context)
  {
    ArgumentNullException.ThrowIfNull(canvas);
    ArgumentNullException.ThrowIfNull(context);
    if (context.Document.HitTester is not { } hitTester)
    {
      return;
    }

    using var fill = new SKPaint { IsAntialias = true, Color = BadgeColor };
    using var ink = new SKPaint { IsAntialias = true, Color = SKColors.White };
    using var font = new SKFont { Size = TextSize * context.PixelDensity, Embolden = true };
    foreach (var (roomId, count) in Counts)
    {
      if (!hitTester.TryGetElementBounds(roomId, out var bounds))
      {
        continue;
      }

      var corner = context.ToView(bounds)[2];
      var center = new SKPoint(corner.X - (Inset * context.PixelDensity), corner.Y - (Inset * context.PixelDensity));
      canvas.DrawCircle(center, Radius * context.PixelDensity, fill);
      canvas.DrawText(count.ToString(System.Globalization.CultureInfo.CurrentCulture), center.X, center.Y + (font.Size * 0.36f), SKTextAlign.Center, font, ink);
    }
  }
}
