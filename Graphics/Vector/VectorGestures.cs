namespace CodeSoupCafe.Maui.Graphics.Vector;

using CodeSoupCafe.Maui.Drawing;
using SkiaSharp;

/// <summary>Two fingers: the midpoint pans and the finger distance zooms. RotateGesture also follows the angle.</summary>
public abstract class TwoFingerGesture(bool allowRotation) : IVectorGesture
{
  private const int FingerCount = 2;
  private bool isActive;

  public VectorGestureResult OnTouch(VectorTouch touch, VectorGestureContext context)
  {
    switch (touch.Action)
    {
      case VectorTouchAction.Pressed when context.Pointers.Count == FingerCount:
        isActive = true;
        return VectorGestureResult.Owned;

      case VectorTouchAction.Moved when isActive && context.Pointers.Count == FingerCount && context.Pointers.TryGetValue(touch.Id, out var moving):
        var other = context.Pointers.Values.First(pointer => pointer.Id != touch.Id).Location;
        var midpoint = new SKPoint((moving.Location.X + other.X) / 2f, (moving.Location.Y + other.Y) / 2f);
        context.ApplyViewChange(VectorViewportMath.TwoFingerChange(moving.PreviousLocation, moving.Location, other, allowRotation), midpoint);
        return VectorGestureResult.Handled;

      // One finger left: pass its moves on, so a pan can take them.
      case VectorTouchAction.Released when isActive:
        isActive = false;
        return VectorGestureResult.Handled;

      default:
        return VectorGestureResult.NotHandled;
    }
  }

  public void Cancel() => isActive = false;
}

/// <summary>Two-finger zoom and pan, no rotation. In the default list.</summary>
public sealed class PinchZoomGesture() : TwoFingerGesture(allowRotation: false);

/// <summary>Two-finger zoom, pan, and rotation. Opt-in: put it before PinchZoomGesture, or in its place.</summary>
public sealed class RotateGesture() : TwoFingerGesture(allowRotation: true);

/// <summary>One finger drag. It takes the sequence once the finger passes the touch slop.</summary>
public sealed class PanGesture : IVectorGesture
{
  private bool isPanning;

  public VectorGestureResult OnTouch(VectorTouch touch, VectorGestureContext context)
  {
    switch (touch.Action)
    {
      case VectorTouchAction.Moved when context.Pointers.Count == 1 && context.Pointers.TryGetValue(touch.Id, out var pointer) && pointer.HasMoved:
        var delta = pointer.Location - pointer.PreviousLocation;
        context.ApplyViewChange(SKMatrix.CreateTranslation(delta.X, delta.Y), pointer.Location);
        isPanning = true;
        return VectorGestureResult.Owned;

      case VectorTouchAction.Released when isPanning:
        isPanning = false;
        return VectorGestureResult.Handled;

      default:
        return VectorGestureResult.NotHandled;
    }
  }

  public void Cancel() => isPanning = false;
}

/// <summary>Tap, press again, slide up to zoom in or down to zoom out. Wraps TapZoomGestureRecognizer.</summary>
public sealed class TapZoomGesture : IVectorGesture
{
  private TapZoomGestureRecognizer? recognizer;
  private float recognizerDensity;
  private VectorViewportState zoomStart;
  private bool isZooming;

  public VectorGestureResult OnTouch(VectorTouch touch, VectorGestureContext context)
  {
    var tapZoom = RecognizerFor(context);
    TapZoomResult result;
    switch (touch.Action)
    {
      case VectorTouchAction.Pressed:
        result = tapZoom.Press(touch.Id, touch.Location, touch.Time, drawsOnTap: false);
        break;
      case VectorTouchAction.Moved:
        result = tapZoom.Move(touch.Id, touch.Location);
        break;
      case VectorTouchAction.Released:
        result = tapZoom.Release(touch.Id, touch.Time);
        break;
      default:
        return VectorGestureResult.NotHandled;
    }

    if (result.IsZoom)
    {
      if (!isZooming)
      {
        isZooming = true;
        zoomStart = context.State;
      }

      // The scale is the total since the slide began, so it applies to the state at the start.
      context.SetState(VectorViewportMath.ZoomAt(zoomStart, result.Scale, result.Pivot, context.ViewSize, context.Document.Bounds, context.Limits));
      return VectorGestureResult.Owned;
    }

    // A held press: armed for a slide, or the release that ends a zoom.
    if (!result.ForwardCurrent && result.ReplayPress is null)
    {
      if (touch.Action == VectorTouchAction.Released)
      {
        isZooming = false;
        return VectorGestureResult.Handled;
      }

      return VectorGestureResult.Owned;
    }

    return VectorGestureResult.NotHandled;
  }

  public void Cancel()
  {
    recognizer?.Cancel();
    isZooming = false;
  }

  // The thresholds are in view pixels, so the recognizer is rebuilt when the density changes between sequences.
  private TapZoomGestureRecognizer RecognizerFor(VectorGestureContext context)
  {
    if (recognizer is null || (recognizerDensity != context.PixelDensity && !recognizer.HasActivePointer))
    {
      recognizerDensity = context.PixelDensity;
      var scalePerPixel = (float)Math.Pow(2, 1 / (VectorGestureDefaults.ZoomDoublingSlide * context.PixelDensity));
      recognizer = new TapZoomGestureRecognizer(new TapZoomSettings(
        VectorGestureDefaults.DoubleTapWindow,
        VectorGestureDefaults.DoubleTapRadius * context.PixelDensity,
        context.TouchSlop,
        scalePerPixel));
    }

    return recognizer;
  }
}

/// <summary>Two taps zoom in at the tap. At the maximum scale, two taps zoom out to fit.</summary>
public sealed class DoubleTapZoomGesture : IVectorGesture
{
  private SKPoint? lastTapLocation;
  private TimeSpan lastTapTime;

  public VectorGestureResult OnTouch(VectorTouch touch, VectorGestureContext context)
  {
    if (touch.Action != VectorTouchAction.Released || context.Pointers.Count != 1)
    {
      return VectorGestureResult.NotHandled;
    }

    if (!context.IsTap(touch.Id))
    {
      lastTapLocation = null;
      return VectorGestureResult.NotHandled;
    }

    // The window runs from the first release to the second press, as in tap zoom, so a slow second tap still counts.
    if (lastTapLocation is { } first
        && context.Pointers[touch.Id].PressTime - lastTapTime <= VectorGestureDefaults.DoubleTapWindow
        && SKPoint.Distance(first, touch.Location) <= VectorGestureDefaults.DoubleTapRadius * context.PixelDensity)
    {
      lastTapLocation = null;
      context.SetState(ZoomedState(touch.Location, context));
      return VectorGestureResult.Handled;
    }

    lastTapLocation = touch.Location;
    lastTapTime = touch.Time;
    return VectorGestureResult.NotHandled;
  }

  // The first tap belongs to an earlier sequence, so a claim in this sequence does not clear it. The time window does.
  public void Cancel()
  {
  }

  private static VectorViewportState ZoomedState(SKPoint location, VectorGestureContext context)
  {
    var state = context.State;
    if (state.Scale >= context.Limits.Maximum)
    {
      return VectorViewportMath.Fit(context.Document.Bounds) with { Rotation = state.Rotation };
    }

    return VectorViewportMath.ZoomAt(state, VectorGestureDefaults.DoubleTapZoomFactor, location, context.ViewSize, context.Document.Bounds, context.Limits);
  }
}

/// <summary>Mouse wheel or trackpad scroll zooms at the pointer.</summary>
public sealed class WheelZoomGesture : IVectorGesture
{
  public VectorGestureResult OnTouch(VectorTouch touch, VectorGestureContext context)
  {
    if (touch.Action != VectorTouchAction.WheelChanged || touch.WheelDelta == 0)
    {
      return VectorGestureResult.NotHandled;
    }

    var factor = Math.Pow(VectorGestureDefaults.WheelZoomFactorPerNotch, touch.WheelDelta / VectorGestureDefaults.WheelUnitsPerNotch);
    context.SetState(VectorViewportMath.ZoomAt(context.State, factor, touch.Location, context.ViewSize, context.Document.Bounds, context.Limits));
    return VectorGestureResult.Handled;
  }

  public void Cancel()
  {
  }
}

/// <summary>A tap hit tests the document and selects the element. A tap on no element clears the selection. Needs a document with a hit tester.</summary>
public sealed class TapSelectGesture : IVectorGesture
{
  public VectorGestureResult OnTouch(VectorTouch touch, VectorGestureContext context)
  {
    if (touch.Action != VectorTouchAction.Released || context.Pointers.Count != 1 || !context.IsTap(touch.Id) || context.Document.HitTester is not { } hitTester)
    {
      return VectorGestureResult.NotHandled;
    }

    var picturePoint = context.ToPicture(touch.Location);
    context.SelectElement(hitTester.FindElementAt(picturePoint), picturePoint);
    return VectorGestureResult.Handled;
  }

  public void Cancel()
  {
  }
}
