namespace CodeSoupCafe.Maui.Graphics.Vector;

using SkiaSharp;

/// <summary>Pure viewport math. Every change is a view-space matrix applied to the current view matrix, then read back as a state.</summary>
public static class VectorViewportMath
{
  /// <summary>The state that shows the whole picture.</summary>
  public static VectorViewportState Fit(SKRect pictureBounds) => new(1, pictureBounds.MidX, pictureBounds.MidY, 0);

  /// <summary>The picture-to-view matrix for a state.</summary>
  public static SKMatrix ToMatrix(VectorViewportState state, SKSize viewSize, SKRect pictureBounds)
  {
    var pixelsPerUnit = (float)(FitMatrix.MaxScaleRatio(viewSize.Width, viewSize.Height, pictureBounds) * state.Scale);
    return SKMatrix.CreateTranslation(viewSize.Width / 2f, viewSize.Height / 2f)
      .PreConcat(SKMatrix.CreateRotationDegrees((float)state.Rotation))
      .PreConcat(SKMatrix.CreateScale(pixelsPerUnit, pixelsPerUnit))
      .PreConcat(SKMatrix.CreateTranslation((float)-state.CenterX, (float)-state.CenterY));
  }

  /// <summary>Reads a state back from a picture-to-view matrix that has only translation, rotation and a uniform scale.</summary>
  public static VectorViewportState FromMatrix(SKMatrix matrix, SKSize viewSize, SKRect pictureBounds)
  {
    var pixelsPerUnit = Math.Sqrt((matrix.ScaleX * matrix.ScaleX) + (matrix.SkewY * matrix.SkewY));
    var rotation = Math.Atan2(matrix.SkewY, matrix.ScaleX) * 180 / Math.PI;
    var center = Invert(matrix).MapPoint(viewSize.Width / 2f, viewSize.Height / 2f);
    return new VectorViewportState(pixelsPerUnit / FitMatrix.MaxScaleRatio(viewSize.Width, viewSize.Height, pictureBounds), center.X, center.Y, rotation);
  }

  /// <summary>Applies a view-space change. The scale is held inside the limits around the pivot, and the center stays inside the picture.</summary>
  public static VectorViewportState ApplyViewChange(VectorViewportState state, SKMatrix viewChange, SKPoint viewPivot, SKSize viewSize, SKRect pictureBounds, VectorScaleLimits limits)
  {
    var changed = ToMatrix(state, viewSize, pictureBounds).PostConcat(viewChange);
    var next = FromMatrix(changed, viewSize, pictureBounds);
    var clampedScale = limits.Clamp(next.Scale);
    if (clampedScale != next.Scale)
    {
      var correction = (float)(clampedScale / next.Scale);
      next = FromMatrix(changed.PostConcat(SKMatrix.CreateScale(correction, correction, viewPivot.X, viewPivot.Y)), viewSize, pictureBounds);
    }

    return ClampCenter(next with { Scale = clampedScale }, pictureBounds);
  }

  /// <summary>Zooms by a factor and keeps the picture point under the pivot in place.</summary>
  public static VectorViewportState ZoomAt(VectorViewportState state, double factor, SKPoint viewPivot, SKSize viewSize, SKRect pictureBounds, VectorScaleLimits limits) =>
    ApplyViewChange(state, SKMatrix.CreateScale((float)factor, (float)factor, viewPivot.X, viewPivot.Y), viewPivot, viewSize, pictureBounds, limits);

  /// <summary>Moves the content by a view-space delta, as a finger drag does.</summary>
  public static VectorViewportState Pan(VectorViewportState state, SKPoint viewDelta, SKSize viewSize, SKRect pictureBounds, VectorScaleLimits limits) =>
    ApplyViewChange(state, SKMatrix.CreateTranslation(viewDelta.X, viewDelta.Y), ViewCenter(viewSize), viewSize, pictureBounds, limits);

  /// <summary>Rotates by degrees around a view point.</summary>
  public static VectorViewportState Rotate(VectorViewportState state, double degrees, SKPoint viewPivot, SKSize viewSize, SKRect pictureBounds, VectorScaleLimits limits) =>
    ApplyViewChange(state, SKMatrix.CreateRotationDegrees((float)degrees, viewPivot.X, viewPivot.Y), viewPivot, viewSize, pictureBounds, limits);

  /// <summary>The state that fits a picture-space rectangle. The rotation stays as it is.</summary>
  public static VectorViewportState ZoomToRect(VectorViewportState state, SKRect pictureRect, SKSize viewSize, SKRect pictureBounds, VectorScaleLimits limits)
  {
    var scale = FitMatrix.MaxScaleRatio(viewSize.Width, viewSize.Height, pictureRect) / FitMatrix.MaxScaleRatio(viewSize.Width, viewSize.Height, pictureBounds);
    return ClampCenter(new VectorViewportState(limits.Clamp(scale), pictureRect.MidX, pictureRect.MidY, state.Rotation), pictureBounds);
  }

  /// <summary>The view change when one finger of two moves: the midpoint follows, the scale follows the finger distance, and the angle follows only when allowed.</summary>
  public static SKMatrix TwoFingerChange(SKPoint previous, SKPoint current, SKPoint other, bool allowRotation)
  {
    var previousSpan = previous - other;
    var currentSpan = current - other;
    var previousLength = previousSpan.Length;
    var currentLength = currentSpan.Length;
    if (previousLength <= 0 || currentLength <= 0)
    {
      return SKMatrix.Identity;
    }

    var previousMidpoint = new SKPoint((previous.X + other.X) / 2f, (previous.Y + other.Y) / 2f);
    var currentMidpoint = new SKPoint((current.X + other.X) / 2f, (current.Y + other.Y) / 2f);
    var factor = currentLength / previousLength;
    var change = SKMatrix.CreateTranslation(currentMidpoint.X - previousMidpoint.X, currentMidpoint.Y - previousMidpoint.Y)
      .PostConcat(SKMatrix.CreateScale(factor, factor, currentMidpoint.X, currentMidpoint.Y));
    if (allowRotation)
    {
      var radians = Math.Atan2(currentSpan.Y, currentSpan.X) - Math.Atan2(previousSpan.Y, previousSpan.X);
      change = change.PostConcat(SKMatrix.CreateRotation((float)radians, currentMidpoint.X, currentMidpoint.Y));
    }

    return change;
  }

  public static SKPoint ViewToPicture(SKPoint viewPoint, VectorViewportState state, SKSize viewSize, SKRect pictureBounds) =>
    Invert(ToMatrix(state, viewSize, pictureBounds)).MapPoint(viewPoint);

  public static SKPoint PictureToView(SKPoint picturePoint, VectorViewportState state, SKSize viewSize, SKRect pictureBounds) =>
    ToMatrix(state, viewSize, pictureBounds).MapPoint(picturePoint);

  /// <summary>The picture-space corners of the view, in view order: top left, top right, bottom right, bottom left.</summary>
  public static SKPoint[] VisibleCorners(VectorViewportState state, SKSize viewSize, SKRect pictureBounds) =>
    Invert(ToMatrix(state, viewSize, pictureBounds)).MapPoints([new SKPoint(0, 0), new SKPoint(viewSize.Width, 0), new SKPoint(viewSize.Width, viewSize.Height), new SKPoint(0, viewSize.Height)]);

  public static VectorViewportState ClampCenter(VectorViewportState state, SKRect pictureBounds) =>
    state with
    {
      CenterX = Math.Clamp(state.CenterX, pictureBounds.Left, pictureBounds.Right),
      CenterY = Math.Clamp(state.CenterY, pictureBounds.Top, pictureBounds.Bottom),
    };

  private static SKPoint ViewCenter(SKSize viewSize) => new(viewSize.Width / 2f, viewSize.Height / 2f);

  private static SKMatrix Invert(SKMatrix matrix) =>
    matrix.TryInvert(out var inverse) ? inverse : throw new InvalidOperationException("The viewport matrix cannot be inverted. The view or the picture has no size.");
}
