namespace CodeSoupCafe.Maui.Drawing;

using SkiaSharp;

/// <summary>Thresholds in the same units as the touch points, usually canvas pixels.</summary>
public sealed record TapZoomSettings(TimeSpan Window, float Radius, float Slop, float ScalePerUnit);

/// <summary>What the caller does with a touch. The order is: undo, replay the held press for pointer ReplayId, replay its release, zoom, forward the current touch.</summary>
/// <remarks>Scale is the total since the slide began, so a caller can sample it and drop the values between.</remarks>
public sealed record TapZoomResult(
  bool UndoFirstTap = false,
  SKPoint? ReplayPress = null,
  long ReplayId = 0,
  bool ReplayRelease = false,
  float Scale = 1,
  SKPoint Pivot = default,
  bool ForwardCurrent = false,
  bool IsZoom = false)
{
  public static readonly TapZoomResult Forward = new(ForwardCurrent: true);
  public static readonly TapZoomResult Hold = new();
}

/// <summary>Tap, press again, then slide up to zoom in or down to zoom out. A pure state machine: the caller owns the touches and the matrix.</summary>
public sealed class TapZoomGestureRecognizer
{
  private readonly TapZoomSettings settings;
  private TapZoomState state = TapZoomState.Idle;
  private int activePointerCount;
  private int maxPointerCount;
  private SKPoint pressStart;
  private bool pressMoved;
  private bool pressDrawsOnTap;
  private SKPoint tapPoint;
  private TimeSpan tapTime;
  private bool tapDrewSomething;
  private long heldId;
  private SKPoint heldPoint;
  private SKPoint lastPoint;
  private bool undoPending;

  public TapZoomGestureRecognizer(TapZoomSettings settings)
  {
    this.settings = settings;
  }

  /// <summary>True while a finger is down. The caller must not swap the recognizer then.</summary>
  public bool HasActivePointer => activePointerCount > 0;

  /// <summary>True from the first zoom result until release, cancel, or a second finger. Other touches leave it on.</summary>
  public bool IsZooming => state == TapZoomState.Zooming;

  /// <summary>A tap that happened outside the canvas, such as on a menu backdrop, counts as the first tap. It drew nothing.</summary>
  public void ArmFromExternalTap(SKPoint point, TimeSpan time)
  {
    Reset();
    state = TapZoomState.Tapped;
    tapPoint = point;
    tapTime = time;
    tapDrewSomething = false;
  }

  public void Reset()
  {
    state = TapZoomState.Idle;
    activePointerCount = 0;
    maxPointerCount = 0;
    pressMoved = false;
    undoPending = false;
  }

  /// <summary>drawsOnTap: true when a press and release with no slide adds a stroke the caller can undo.</summary>
  public TapZoomResult Press(long id, SKPoint point, TimeSpan time, bool drawsOnTap)
  {
    activePointerCount++;
    maxPointerCount = Math.Max(maxPointerCount, activePointerCount);

    switch (state)
    {
      case TapZoomState.Tapped when activePointerCount == 1 && IsSecondTap(point, time):
        state = TapZoomState.Armed;
        heldId = id;
        heldPoint = point;
        lastPoint = point;
        undoPending = tapDrewSomething;
        return TapZoomResult.Hold;

      case TapZoomState.Armed:
      case TapZoomState.Zooming:
        // A second finger: the held press joins the two-finger manipulation where the finger is now.
        var held = lastPoint;
        BeginForwardedPress(held, false);
        return new TapZoomResult(ReplayPress: held, ReplayId: heldId, ForwardCurrent: true);

      default:
        if (activePointerCount == 1)
          BeginForwardedPress(point, drawsOnTap);
        else
          state = TapZoomState.Idle;
        return TapZoomResult.Forward;
    }
  }

  public TapZoomResult Move(long id, SKPoint point)
  {
    switch (state)
    {
      case TapZoomState.Armed when id == heldId:
        var deltaX = Math.Abs(point.X - heldPoint.X);
        var deltaY = Math.Abs(point.Y - heldPoint.Y);

        if (deltaY >= settings.Slop && deltaY >= deltaX)
        {
          state = TapZoomState.Zooming;
          lastPoint = point;
          var undo = undoPending;
          undoPending = false;
          return new TapZoomResult(UndoFirstTap: undo, Scale: ScaleFor(point.Y - heldPoint.Y), Pivot: heldPoint, IsZoom: true);
        }

        if (deltaX >= settings.Slop)
        {
          var held = heldPoint;
          BeginForwardedPress(held, false);
          pressMoved = true;
          return new TapZoomResult(ReplayPress: held, ReplayId: heldId, ForwardCurrent: true);
        }

        return TapZoomResult.Hold;

      case TapZoomState.Zooming when id == heldId:
        lastPoint = point;
        return new TapZoomResult(Scale: ScaleFor(point.Y - heldPoint.Y), Pivot: heldPoint, IsZoom: true);

      case TapZoomState.Idle:
        if (!pressMoved && Distance(point, pressStart) > settings.Slop)
          pressMoved = true;
        return TapZoomResult.Forward;

      default:
        return TapZoomResult.Forward;
    }
  }

  public TapZoomResult Release(long id, TimeSpan time)
  {
    activePointerCount = Math.Max(0, activePointerCount - 1);

    switch (state)
    {
      case TapZoomState.Armed when id == heldId:
        // A double tap with no slide: the second tap draws as a plain tap would.
        var held = heldPoint;
        state = TapZoomState.Idle;
        return new TapZoomResult(ReplayPress: held, ReplayId: heldId, ReplayRelease: true);

      case TapZoomState.Zooming when id == heldId:
        state = TapZoomState.Idle;
        return TapZoomResult.Hold;

      case TapZoomState.Idle when activePointerCount == 0:
        if (!pressMoved && maxPointerCount == 1)
        {
          state = TapZoomState.Tapped;
          tapPoint = pressStart;
          tapTime = time;
          tapDrewSomething = pressDrawsOnTap;
        }

        maxPointerCount = 0;
        return TapZoomResult.Forward;

      default:
        return TapZoomResult.Forward;
    }
  }

  public TapZoomResult Cancel()
  {
    Reset();
    return TapZoomResult.Forward;
  }

  private bool IsSecondTap(SKPoint point, TimeSpan time) =>
    time - tapTime <= settings.Window && Distance(point, tapPoint) <= settings.Radius;

  private void BeginForwardedPress(SKPoint point, bool drawsOnTap)
  {
    state = TapZoomState.Idle;
    pressStart = point;
    pressMoved = false;
    pressDrawsOnTap = drawsOnTap;
    undoPending = false;
  }

  // Up (negative delta) zooms in, down zooms out.
  private float ScaleFor(float deltaY) => (float)Math.Pow(settings.ScalePerUnit, -deltaY);

  private static float Distance(SKPoint first, SKPoint second) => SKPoint.Distance(first, second);

  private enum TapZoomState
  {
    Idle = 0,
    Tapped = 1,
    Armed = 2,
    Zooming = 3,
  }
}
