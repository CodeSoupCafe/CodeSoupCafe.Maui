namespace CodeSoupCafe.Maui.Graphics.Vector;

using ReactiveUI;
using ReactiveUI.SourceGenerators;
using SkiaSharp;

/// <summary>The shared viewport of a vector canvas and its minimap. Values are in picture space, so a view resize does not change them.</summary>
public sealed partial class VectorViewport : ReactiveObject
{
  private readonly object gate = new();
  private int activeGestureCount;
  private VectorViewportState? deferredState;

  [Reactive]
  private double scale = 1;

  [Reactive]
  private double centerX;

  [Reactive]
  private double centerY;

  [Reactive]
  private double rotation;

  [Reactive]
  private double minimumScale = VectorScaleLimits.DefaultMinimum;

  [Reactive]
  private double maximumScale = VectorScaleLimits.DefaultMaximum;

  /// <summary>The pixel size of the canvas that shows this viewport, so a minimap can draw its visible area. Not part of State. With two canvases, the last one painted sets it.</summary>
  [Reactive]
  private SKSize viewSize;

  public VectorViewportState State => new(Scale, CenterX, CenterY, Rotation);

  public VectorScaleLimits Limits => new(MinimumScale, MaximumScale);

  /// <summary>True while a gesture owns the viewport.</summary>
  public bool IsGestureActive
  {
    get
    {
      lock (gate)
      {
        return activeGestureCount > 0;
      }
    }
  }

  /// <summary>Counts every state that Apply wrote. A view reads it to tell a restored or agent-set state from an untouched one.</summary>
  public int AppliedStateVersion { get; private set; }

  /// <summary>Sets all four values from outside a gesture, from any thread. While a gesture is active, the last state waits and applies on release.</summary>
  public void Apply(VectorViewportState state)
  {
    lock (gate)
    {
      if (activeGestureCount > 0)
      {
        deferredState = state;
        return;
      }

      ApplyNow(state);
      AppliedStateVersion++;
    }
  }

  /// <summary>Sets all four values from the gesture that owns the viewport.</summary>
  public void ApplyFromGesture(VectorViewportState state)
  {
    lock (gate)
    {
      ApplyNow(state);
    }
  }

  /// <summary>Marks a gesture as active until the lease is disposed. Leases nest, for example a canvas and its minimap.</summary>
  public IDisposable BeginGesture()
  {
    lock (gate)
    {
      activeGestureCount++;
    }

    return new GestureLease(this);
  }

  private void EndGesture()
  {
    VectorViewportState? waiting = null;
    lock (gate)
    {
      activeGestureCount--;
      if (activeGestureCount == 0)
      {
        waiting = deferredState;
        deferredState = null;
      }
    }

    if (waiting is { } state)
    {
      Apply(state);
    }
  }

  // Subscribers see one batch of changes.
  private void ApplyNow(VectorViewportState state)
  {
    using (DelayChangeNotifications())
    {
      Scale = state.Scale;
      CenterX = state.CenterX;
      CenterY = state.CenterY;
      Rotation = state.Rotation;
    }
  }

  private sealed class GestureLease(VectorViewport owner) : IDisposable
  {
    private bool isDisposed;

    public void Dispose()
    {
      if (isDisposed)
      {
        return;
      }

      isDisposed = true;
      owner.EndGesture();
    }
  }
}
