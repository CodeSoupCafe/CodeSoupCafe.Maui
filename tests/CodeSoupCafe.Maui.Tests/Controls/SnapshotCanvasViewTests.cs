using CodeSoupCafe.Maui.Controls;
using SkiaSharp;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class SnapshotCanvasViewTests
{
  private sealed class CountingTile : SnapshotCanvasView
  {
    public int DrawCount { get; private set; }

    public bool IsDataReady { get; set; } = true;

    protected override bool DrawContent(SKCanvas canvas, SKImageInfo info)
    {
      DrawCount++;
      if (!IsDataReady)
      {
        return false;
      }

      canvas.DrawColor(SKColors.Red);
      return true;
    }
  }

  private static readonly SKImageInfo Info = new(32, 32);

  [Fact]
  public void SecondPaint_ReusesTheSnapshot()
  {
    using var tile = new CountingTile();
    using var surface = SKSurface.Create(Info);

    tile.Paint(surface, Info);
    tile.Paint(surface, Info);

    tile.DrawCount.Should().Be(1);
    tile.HasSnapshot.Should().BeTrue();
  }

  [Fact]
  public void RecreatedSurface_DrawsTheSnapshotWithoutRedrawing()
  {
    using var tile = new CountingTile();
    using var first = SKSurface.Create(Info);
    using var second = SKSurface.Create(Info);

    tile.Paint(first, Info);
    tile.Paint(second, Info);

    tile.DrawCount.Should().Be(1);
    using var pixels = second.Snapshot();
    using var bitmap = SKBitmap.FromImage(pixels);
    bitmap.GetPixel(16, 16).Should().Be(SKColors.Red);
  }

  [Fact]
  public void NewSurfaceSize_DrawsAgain()
  {
    using var tile = new CountingTile();
    var larger = new SKImageInfo(64, 64);
    using var small = SKSurface.Create(Info);
    using var large = SKSurface.Create(larger);

    tile.Paint(small, Info);
    tile.Paint(large, larger);

    tile.DrawCount.Should().Be(2);
  }

  [Fact]
  public void Unbind_FreesTheSnapshot()
  {
    using var tile = new CountingTile();
    using var surface = SKSurface.Create(Info);
    tile.Paint(surface, Info);

    tile.BindingContext = new object();

    tile.HasSnapshot.Should().BeFalse();
  }

  [Fact]
  public void InvalidateContent_FreesTheSnapshotAndDrawsAgain()
  {
    using var tile = new CountingTile();
    using var surface = SKSurface.Create(Info);
    tile.Paint(surface, Info);

    tile.InvalidateContent();
    tile.Paint(surface, Info);

    tile.DrawCount.Should().Be(2);
  }

  [Fact]
  public void DataNotReady_KeepsNoSnapshotAndDrawsOnTheNextPaint()
  {
    using var tile = new CountingTile { IsDataReady = false };
    using var surface = SKSurface.Create(Info);

    tile.Paint(surface, Info);
    tile.HasSnapshot.Should().BeFalse();

    tile.IsDataReady = true;
    tile.Paint(surface, Info);

    tile.DrawCount.Should().Be(2);
    tile.HasSnapshot.Should().BeTrue();
  }

  [Fact]
  public void EncodeSnapshot_BeforeFirstDraw_IsNull()
  {
    using var tile = new CountingTile();

    tile.EncodeSnapshot().Should().BeNull();
  }

  [Fact]
  public void EncodeSnapshot_AfterDraw_IsPngOfTheContent()
  {
    using var tile = new CountingTile();
    using var surface = SKSurface.Create(Info);
    tile.Paint(surface, Info);

    using var data = tile.EncodeSnapshot();

    data.Should().NotBeNull();
    using var bitmap = SKBitmap.Decode(data);
    bitmap.Width.Should().Be(Info.Width);
    bitmap.GetPixel(16, 16).Should().Be(SKColors.Red);
  }

  [Fact]
  public void Dispose_FreesTheSnapshot()
  {
    var tile = new CountingTile();
    using var surface = SKSurface.Create(Info);
    tile.Paint(surface, Info);

    tile.Dispose();

    tile.HasSnapshot.Should().BeFalse();
  }
}
