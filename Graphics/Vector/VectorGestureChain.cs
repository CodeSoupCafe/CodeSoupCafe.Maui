namespace CodeSoupCafe.Maui.Graphics.Vector;

using SkiaSharp;

public enum VectorTouchAction
{
  Pressed = 0,
  Moved = 1,
  Released = 2,
  Cancelled = 3,
  WheelChanged = 4,
}

public enum VectorGestureResult
{
  /// <summary>The next gesture in the list gets the touch.</summary>
  NotHandled = 0,

  /// <summary>The touch stops here. Ownership does not change.</summary>
  Handled = 1,

  /// <summary>The touch stops here, and this gesture owns the touch sequence until the last pointer is up.</summary>
  Owned = 2,
}

/// <summary>One input event in view pixels. Time comes from a monotonic clock. WheelDelta is in wheel units (120 per notch).</summary>
public readonly record struct VectorTouch(long Id, VectorTouchAction Action, SKPoint Location, TimeSpan Time, int WheelDelta = 0);

/// <summary>A finger or mouse button that is down.</summary>
public sealed class VectorPointer(long id, SKPoint pressLocation, TimeSpan pressTime)
{
  public long Id { get; } = id;

  public SKPoint PressLocation { get; } = pressLocation;

  public TimeSpan PressTime { get; } = pressTime;

  public SKPoint PreviousLocation { get; internal set; } = pressLocation;

  public SKPoint Location { get; internal set; } = pressLocation;

  /// <summary>True once the pointer went past the touch slop from its press location.</summary>
  public bool HasMoved { get; internal set; }
}

/// <summary>One gesture in the chain (Chain of Responsibility).</summary>
public interface IVectorGesture
{
  VectorGestureResult OnTouch(VectorTouch touch, VectorGestureContext context);

  /// <summary>Another gesture took the touch sequence, or the view cancelled it. Drop the state of the current sequence.</summary>
  void Cancel();
}

/// <summary>What the view gives the chain for each touch. PixelDensity is view pixels per device-independent unit.</summary>
public sealed record VectorGestureTarget(VectorViewport Viewport, VectorDocument Document, SKSize ViewSize, float PixelDensity, Action<string?, SKPoint> SelectElement);

/// <summary>What a gesture sees for one touch, and the viewport writes it may make.</summary>
public sealed class VectorGestureContext
{
  private readonly VectorGestureTarget target;

  internal VectorGestureContext(VectorGestureTarget target, IReadOnlyDictionary<long, VectorPointer> pointers, int maximumPointerCount)
  {
    this.target = target;
    Pointers = pointers;
    MaximumPointerCount = maximumPointerCount;
  }

  /// <summary>The pointers that are down. A released pointer is still here while its release is handled.</summary>
  public IReadOnlyDictionary<long, VectorPointer> Pointers { get; }

  /// <summary>The most pointers that were down at the same time in this touch sequence.</summary>
  public int MaximumPointerCount { get; }

  public VectorViewport Viewport => target.Viewport;

  public VectorDocument Document => target.Document;

  public SKSize ViewSize => target.ViewSize;

  public float PixelDensity => target.PixelDensity;

  public float TouchSlop => VectorGestureDefaults.TouchSlop * target.PixelDensity;

  public VectorViewportState State => target.Viewport.State;

  public VectorScaleLimits Limits => target.Viewport.Limits;

  /// <summary>True when the pointer is the only one of its sequence and never went past the touch slop.</summary>
  public bool IsTap(long pointerId) => MaximumPointerCount == 1 && Pointers.TryGetValue(pointerId, out var pointer) && !pointer.HasMoved;

  public SKPoint ToPicture(SKPoint viewPoint) => VectorViewportMath.ViewToPicture(viewPoint, State, ViewSize, Document.Bounds);

  public void ApplyViewChange(SKMatrix viewChange, SKPoint viewPivot)
  {
    if (IsFinite(viewChange))
    {
      SetState(VectorViewportMath.ApplyViewChange(State, viewChange, viewPivot, ViewSize, Document.Bounds, Limits));
    }
  }

  public void SetState(VectorViewportState state) => target.Viewport.ApplyFromGesture(state);

  /// <summary>Sets the selection. A null id clears it.</summary>
  public void SelectElement(string? elementId, SKPoint picturePoint) => target.SelectElement(elementId, picturePoint);

  private static bool IsFinite(SKMatrix matrix) =>
    float.IsFinite(matrix.ScaleX) && float.IsFinite(matrix.SkewX) && float.IsFinite(matrix.TransX)
    && float.IsFinite(matrix.SkewY) && float.IsFinite(matrix.ScaleY) && float.IsFinite(matrix.TransY);
}

/// <summary>Thresholds in device-independent units. The context turns them into view pixels.</summary>
public static class VectorGestureDefaults
{
  public const float TouchSlop = 8;
  public const float DoubleTapRadius = 40;
  public const double ZoomDoublingSlide = 100;
  public const double DoubleTapZoomFactor = 2;
  public const double WheelZoomFactorPerNotch = 1.2;
  public const double WheelUnitsPerNotch = 120;

  public static TimeSpan DoubleTapWindow { get; } = TimeSpan.FromMilliseconds(300);

  /// <summary>The default chain: pinch, tap zoom, pan, double tap, wheel, tap select. The order is part of the design: tap zoom claims a second press before pan sees it.</summary>
  public static IReadOnlyList<IVectorGesture> CreateDefaultGestures() =>
    [new PinchZoomGesture(), new TapZoomGesture(), new PanGesture(), new DoubleTapZoomGesture(), new WheelZoomGesture(), new TapSelectGesture()];
}

/// <summary>Offers each touch to the gestures in order. The first gesture that returns Owned owns the sequence; when the owner passes a touch, the others get it.</summary>
public sealed class VectorGestureChain(IReadOnlyList<IVectorGesture> gestures)
{
  private readonly IVectorGesture[] gestures = gestures.ToArray();
  private readonly Dictionary<long, VectorPointer> pointers = [];
  private IVectorGesture? owner;
  private IDisposable? viewportLease;
  private int maximumPointerCount;

  /// <summary>True while a pointer is down.</summary>
  public bool IsActive => pointers.Count > 0;

  /// <summary>True when a gesture handled the touch.</summary>
  public bool Dispatch(VectorTouch touch, VectorGestureTarget target)
  {
    ArgumentNullException.ThrowIfNull(target);
    if (touch.Action == VectorTouchAction.Cancelled)
    {
      Cancel();
      return true;
    }

    if (!Track(touch, target))
    {
      return false;
    }

    var context = new VectorGestureContext(target, pointers, maximumPointerCount);
    try
    {
      return Route(touch, context) != VectorGestureResult.NotHandled;
    }
    finally
    {
      // A gesture that throws on release must not leave a pointer down or the viewport leased.
      if (touch.Action == VectorTouchAction.Released)
      {
        pointers.Remove(touch.Id);
        if (pointers.Count == 0)
        {
          EndSequence();
        }
      }
    }
  }

  /// <summary>Drops the touch sequence. Every gesture gets Cancel, and a waiting outside viewport write applies.</summary>
  public void Cancel()
  {
    foreach (var gesture in gestures)
    {
      gesture.Cancel();
    }

    pointers.Clear();
    EndSequence();
  }

  // Returns false for a touch that belongs to no pointer, such as a mouse move with no button down.
  private bool Track(VectorTouch touch, VectorGestureTarget target)
  {
    switch (touch.Action)
    {
      case VectorTouchAction.WheelChanged:
        return true;

      case VectorTouchAction.Pressed:
        if (pointers.Count == 0)
        {
          maximumPointerCount = 0;
          viewportLease = target.Viewport.BeginGesture();
        }

        pointers[touch.Id] = new VectorPointer(touch.Id, touch.Location, touch.Time);
        maximumPointerCount = Math.Max(maximumPointerCount, pointers.Count);
        return true;

      default:
        if (!pointers.TryGetValue(touch.Id, out var pointer))
        {
          return false;
        }

        pointer.PreviousLocation = pointer.Location;
        pointer.Location = touch.Location;
        if (SKPoint.Distance(pointer.PressLocation, touch.Location) > VectorGestureDefaults.TouchSlop * target.PixelDensity)
        {
          pointer.HasMoved = true;
        }

        return true;
    }
  }

  private VectorGestureResult Route(VectorTouch touch, VectorGestureContext context)
  {
    if (owner is not null)
    {
      var ownerResult = owner.OnTouch(touch, context);
      if (ownerResult != VectorGestureResult.NotHandled)
      {
        return ownerResult;
      }
    }

    foreach (var gesture in gestures)
    {
      if (ReferenceEquals(gesture, owner))
      {
        continue;
      }

      var result = gesture.OnTouch(touch, context);
      if (result == VectorGestureResult.Owned)
      {
        TakeOwnership(gesture);
      }

      if (result != VectorGestureResult.NotHandled)
      {
        return result;
      }
    }

    return VectorGestureResult.NotHandled;
  }

  // The other gestures stop seeing this sequence, so they drop what they hold for it.
  private void TakeOwnership(IVectorGesture gesture)
  {
    owner = gesture;
    foreach (var other in gestures)
    {
      if (!ReferenceEquals(other, gesture))
      {
        other.Cancel();
      }
    }
  }

  private void EndSequence()
  {
    owner = null;
    viewportLease?.Dispose();
    viewportLease = null;
  }
}
