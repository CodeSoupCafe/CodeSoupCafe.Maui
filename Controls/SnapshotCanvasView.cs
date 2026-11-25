namespace CodeSoupCafe.Maui.Controls;

using ReactiveUI.Primitives;
using CodeSoupCafe.Maui.Behaviors;
using CodeSoupCafe.Maui.Models;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

/// <summary>A canvas tile that draws once into a snapshot and draws the snapshot again when the surface is recreated. Inside a list with a ScrollSettleBehavior it draws only when the list is not moving, and a draw held by a scroll takes its paced turn at the settle.</summary>
public abstract class SnapshotCanvasView : SKCanvasView, IDisposable
{
  private SKImage? snapshot;
  private ScrollSettleBehavior? scrollGate;
  private IDisposable? settledSubscription;
  private bool isDrawPending;
  private bool isDisposed;

  protected SnapshotCanvasView()
  {
    Loaded += OnLoaded;
    Unloaded += OnUnloaded;
  }

  internal bool HasSnapshot => snapshot is not null;

  private bool IsListMoving => scrollGate?.IsMoving == true;

  /// <summary>Draws the content and returns true. Returns false when the data is not ready, so no snapshot is kept and the next paint tries again.</summary>
  protected abstract bool DrawContent(SKCanvas canvas, SKImageInfo info);

  /// <summary>The last snapshot as PNG data, or null before the first draw. The caller owns the data.</summary>
  public SKData? EncodeSnapshot() => snapshot?.Encode(SKEncodedImageFormat.Png, 100);

  /// <summary>Drops the snapshot of this view only, and draws again.</summary>
  public void InvalidateContent()
  {
    ReleaseSnapshot();
    InvalidateSurface();
  }

  public void Dispose()
  {
    if (isDisposed)
    {
      return;
    }

    isDisposed = true;
    Loaded -= OnLoaded;
    Unloaded -= OnUnloaded;
    DetachFromScrollGate();
    ReleaseSnapshot();
    GC.SuppressFinalize(this);
  }

  protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
  {
    base.OnPaintSurface(e);
    Paint(e.Surface, e.Info);
  }

  // A new row model means new content, so the old snapshot goes.
  protected override void OnBindingContextChanged()
  {
    base.OnBindingContextChanged();
    InvalidateContent();
  }

  protected override void OnHandlerChanging(HandlerChangingEventArgs args)
  {
    base.OnHandlerChanging(args);
    if (args.NewHandler is null)
    {
      ReleaseSnapshot();
    }
  }

  internal void Paint(SKSurface surface, SKImageInfo info)
  {
    var canvas = surface.Canvas;
    canvas.Clear(SKColors.Transparent);
    if (isDisposed)
    {
      return;
    }

    var fitsSurface = snapshot is not null && snapshot.Width == info.Width && snapshot.Height == info.Height;
    if (snapshot is not null && (fitsSurface || IsListMoving))
    {
      canvas.DrawImage(snapshot, new SKRect(0, 0, info.Width, info.Height));
      isDrawPending = !fitsSurface;
      return;
    }

    if (IsListMoving)
    {
      isDrawPending = true;
      return;
    }

    var hasDrawn = DrawContent(canvas, info);
    canvas.Flush();
    ReleaseSnapshot();
    if (hasDrawn)
    {
      snapshot = surface.Snapshot();
    }
  }

  private void ReleaseSnapshot()
  {
    snapshot?.Dispose();
    snapshot = null;
  }

  private void OnLoaded(object? sender, EventArgs e)
  {
    DetachFromScrollGate();
    scrollGate = ScrollSettleBehavior.FindFor(this);
    settledSubscription = scrollGate?.Phases
      .Where(phase => phase == ScrollPhase.Settled)
      .Subscribe(_ => OnListSettled());
  }

  private void OnUnloaded(object? sender, EventArgs e) => DetachFromScrollGate();

  // The tile is the key, so two tiles in one row each get their turn.
  private void OnListSettled()
  {
    if (!isDrawPending || scrollGate is null)
    {
      return;
    }

    isDrawPending = false;
    _ = scrollGate.RequestLoad(this, _ =>
    {
      // The turn may come after the tile left the tree; a redraw then has nowhere to go.
      if (!isDisposed && Handler is not null)
      {
        InvalidateSurface();
      }

      return Task.CompletedTask;
    });
  }

  private void DetachFromScrollGate()
  {
    settledSubscription?.Dispose();
    settledSubscription = null;
    scrollGate = null;
  }
}
