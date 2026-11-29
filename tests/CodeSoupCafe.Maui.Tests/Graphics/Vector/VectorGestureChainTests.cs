using CodeSoupCafe.Maui.Graphics.Vector;
using SkiaSharp;

namespace CodeSoupCafe.Maui.Tests.Graphics.Vector;

public class VectorGestureChainTests
{
  private const float Tolerance = 0.01f;

  // The left half is the element "box". The view is 200 x 200 pixels, so the fit is 2 pixels per unit.
  private const string Shapes =
    "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 100 100\">" +
    "<rect id=\"box\" x=\"0\" y=\"0\" width=\"50\" height=\"100\" fill=\"#336699\"/>" +
    "<rect x=\"50\" y=\"0\" width=\"50\" height=\"100\" fill=\"none\"/>" +
    "</svg>";

  [Fact]
  public async Task Drag_PansTheContent()
  {
    var harness = await Harness.CreateAsync();

    harness.Drag(1, new SKPoint(100, 100), new SKPoint(140, 100), steps: 2);

    harness.Viewport.CenterX.Should().BeApproximately(30, Tolerance);
    harness.Viewport.Scale.Should().BeApproximately(1, Tolerance);
    harness.Selections.Should().BeEmpty();
  }

  [Fact]
  public async Task Pinch_ZoomsByTheFingerDistance()
  {
    var harness = await Harness.CreateAsync();

    harness.Press(1, 50, 100);
    harness.Press(2, 150, 100);
    harness.Move(1, 0, 100);
    harness.Release(1, 0, 100);
    harness.Release(2, 150, 100);

    harness.Viewport.Scale.Should().BeApproximately(1.5, Tolerance);
    harness.Selections.Should().BeEmpty();
  }

  [Fact]
  public async Task SecondFingerLifts_TheRemainingFingerPans()
  {
    var harness = await Harness.CreateAsync();

    harness.Press(1, 50, 100);
    harness.Press(2, 150, 100);
    harness.Release(2, 150, 100);
    harness.Move(1, 70, 100);
    harness.Move(1, 90, 100);
    harness.Release(1, 90, 100);

    harness.Viewport.CenterX.Should().BeApproximately(30, Tolerance);
    harness.Selections.Should().BeEmpty();
  }

  [Fact]
  public async Task Tap_SelectsTheElementUnderTheFinger()
  {
    var harness = await Harness.CreateAsync();

    harness.Tap(50, 100);

    harness.Selections.Should().ContainSingle();
    harness.Selections[0].ElementId.Should().Be("box");
    harness.Selections[0].PicturePoint.X.Should().BeApproximately(25, Tolerance);
    harness.Selections[0].PicturePoint.Y.Should().BeApproximately(50, Tolerance);
  }

  [Fact]
  public async Task Tap_OnNoElement_ClearsTheSelection()
  {
    var harness = await Harness.CreateAsync();

    harness.Tap(150, 100);

    harness.Selections.Should().ContainSingle().Which.ElementId.Should().BeNull();
  }

  [Fact]
  public async Task DoubleTap_ZoomsInAndKeepsThePointUnderTheTap()
  {
    var harness = await Harness.CreateAsync();
    var tapPoint = new SKPoint(52, 100);
    var pictureBefore = harness.ToPicture(tapPoint);

    harness.Tap(50, 100);
    harness.Wait(50);
    harness.Tap(tapPoint.X, tapPoint.Y);

    harness.Viewport.Scale.Should().BeApproximately(2, Tolerance);
    var pictureAfter = harness.ToPicture(tapPoint);
    pictureAfter.X.Should().BeApproximately(pictureBefore.X, Tolerance);
    pictureAfter.Y.Should().BeApproximately(pictureBefore.Y, Tolerance);
    harness.Selections.Should().ContainSingle();
  }

  [Fact]
  public async Task DoubleTap_AtTheMaximumScale_ZoomsOutToFit()
  {
    var harness = await Harness.CreateAsync();
    harness.Viewport.Apply(new VectorViewportState(VectorScaleLimits.DefaultMaximum, 40, 40, 0));

    harness.Tap(100, 100);
    harness.Wait(50);
    harness.Tap(100, 100);

    harness.Viewport.Scale.Should().BeApproximately(1, Tolerance);
    harness.Viewport.CenterX.Should().BeApproximately(50, Tolerance);
  }

  [Fact]
  public async Task SlowSecondTap_StillZooms()
  {
    var harness = await Harness.CreateAsync();

    harness.Tap(100, 100);
    harness.Wait(50);
    harness.Press(1, 100, 100);
    harness.Wait(250);
    harness.Release(1, 100, 100);

    harness.Viewport.Scale.Should().BeApproximately(2, Tolerance);
  }

  [Fact]
  public async Task GestureThatThrowsOnRelease_StillEndsTheSequence()
  {
    var harness = await Harness.CreateAsync([new ThrowOnReleaseGesture()]);

    harness.Press(1, 100, 100);
    var release = () => harness.Release(1, 100, 100);

    release.Should().Throw<InvalidOperationException>();
    harness.Viewport.IsGestureActive.Should().BeFalse();
    harness.Chain.IsActive.Should().BeFalse();
  }

  [Fact]
  public async Task Cancel_EndsTheLeaseAndAppliesTheWaitingState()
  {
    var harness = await Harness.CreateAsync();
    var agentState = new VectorViewportState(3, 20, 20, 0);

    harness.Press(1, 100, 100);
    harness.Viewport.Apply(agentState);
    harness.Chain.Cancel();

    harness.Viewport.IsGestureActive.Should().BeFalse();
    harness.Viewport.State.Should().Be(agentState);
  }

  [Fact]
  public async Task TwoTapsOutsideTheWindow_AreTwoTaps()
  {
    var harness = await Harness.CreateAsync();

    harness.Tap(50, 100);
    harness.Wait(400);
    harness.Tap(50, 100);

    harness.Viewport.Scale.Should().BeApproximately(1, Tolerance);
    harness.Selections.Should().HaveCount(2);
  }

  [Fact]
  public async Task TapThenSlideUp_ZoomsIn()
  {
    var harness = await Harness.CreateAsync();

    harness.Tap(150, 100);
    harness.Wait(50);
    harness.Press(1, 150, 100);
    harness.Move(1, 150, 90);
    harness.Move(1, 150, 0);
    harness.Release(1, 150, 0);

    // One slide of 100 units doubles the scale.
    harness.Viewport.Scale.Should().BeApproximately(2, Tolerance);
    harness.Selections.Should().ContainSingle();
  }

  [Fact]
  public async Task Wheel_ZoomsAtThePointer()
  {
    var harness = await Harness.CreateAsync();
    var pointer = new SKPoint(50, 100);
    var pictureBefore = harness.ToPicture(pointer);

    harness.Wheel(pointer.X, pointer.Y, 120);

    harness.Viewport.Scale.Should().BeApproximately(VectorGestureDefaults.WheelZoomFactorPerNotch, Tolerance);
    var pictureAfter = harness.ToPicture(pointer);
    pictureAfter.X.Should().BeApproximately(pictureBefore.X, Tolerance);
    pictureAfter.Y.Should().BeApproximately(pictureBefore.Y, Tolerance);
  }

  [Fact]
  public async Task OutsideApply_DuringAGesture_WaitsForTheRelease()
  {
    var harness = await Harness.CreateAsync();
    var agentState = new VectorViewportState(4, 10, 10, 0);

    harness.Press(1, 100, 100);
    harness.Move(1, 140, 100);
    harness.Viewport.Apply(agentState);
    var duringGesture = harness.Viewport.State;
    harness.Release(1, 140, 100);

    duringGesture.Scale.Should().BeApproximately(1, Tolerance);
    harness.Viewport.State.Should().Be(agentState);
    harness.Viewport.IsGestureActive.Should().BeFalse();
  }

  [Fact]
  public async Task ChainWithoutPan_DragDoesNothing()
  {
    var harness = await Harness.CreateAsync([new TapSelectGesture()]);

    harness.Drag(1, new SKPoint(100, 100), new SKPoint(160, 100), steps: 3);

    harness.Viewport.CenterX.Should().BeApproximately(50, Tolerance);
    harness.Selections.Should().BeEmpty();
  }

  [Fact]
  public async Task RotateGesture_FollowsTheFingerAngle()
  {
    var harness = await Harness.CreateAsync([new RotateGesture()]);

    harness.Press(1, 100, 50);
    harness.Press(2, 100, 150);
    harness.Move(1, 200, 150);
    harness.Release(1, 200, 150);
    harness.Release(2, 100, 150);

    harness.Viewport.Rotation.Should().BeApproximately(90, Tolerance);
    harness.Viewport.Scale.Should().BeApproximately(1, Tolerance);
  }

  [Fact]
  public void TwoFingerChange_WithRotation_MapsBothFingersExactly()
  {
    var previous = new SKPoint(30, 40);
    var current = new SKPoint(90, 10);
    var other = new SKPoint(60, 120);

    var change = VectorViewportMath.TwoFingerChange(previous, current, other, allowRotation: true);

    var movedFinger = change.MapPoint(previous);
    var stillFinger = change.MapPoint(other);
    movedFinger.X.Should().BeApproximately(current.X, Tolerance);
    movedFinger.Y.Should().BeApproximately(current.Y, Tolerance);
    stillFinger.X.Should().BeApproximately(other.X, Tolerance);
    stillFinger.Y.Should().BeApproximately(other.Y, Tolerance);
  }

  private sealed class ThrowOnReleaseGesture : IVectorGesture
  {
    public VectorGestureResult OnTouch(VectorTouch touch, VectorGestureContext context) =>
      touch.Action == VectorTouchAction.Released ? throw new InvalidOperationException("Release failed.") : VectorGestureResult.Owned;

    public void Cancel()
    {
    }
  }

  private sealed class Harness
  {
    private static readonly SKSize ViewSize = new(200, 200);
    private TimeSpan time;

    private Harness(VectorDocument document, IReadOnlyList<IVectorGesture> gestures)
    {
      Document = document;
      Chain = new VectorGestureChain(gestures);
      Viewport.Apply(VectorViewportMath.Fit(document.Bounds));
    }

    public VectorGestureChain Chain { get; }

    public VectorViewport Viewport { get; } = new();

    public VectorDocument Document { get; }

    public List<(string? ElementId, SKPoint PicturePoint)> Selections { get; } = [];

    public static async Task<Harness> CreateAsync(IReadOnlyList<IVectorGesture>? gestures = null) =>
      new(await SvgVectorSource.FromMarkup(Shapes).LoadAsync(CancellationToken.None), gestures ?? VectorGestureDefaults.CreateDefaultGestures());

    public SKPoint ToPicture(SKPoint viewPoint) => VectorViewportMath.ViewToPicture(viewPoint, Viewport.State, ViewSize, Document.Bounds);

    public void Press(long id, float x, float y) => Send(id, VectorTouchAction.Pressed, x, y);

    public void Move(long id, float x, float y) => Send(id, VectorTouchAction.Moved, x, y);

    public void Release(long id, float x, float y) => Send(id, VectorTouchAction.Released, x, y);

    public void Wheel(float x, float y, int delta) => Send(0, VectorTouchAction.WheelChanged, x, y, delta);

    public void Tap(float x, float y)
    {
      Press(1, x, y);
      Release(1, x, y);
    }

    public void Drag(long id, SKPoint from, SKPoint to, int steps)
    {
      Press(id, from.X, from.Y);
      for (var step = 1; step <= steps; step++)
      {
        var fraction = (float)step / steps;
        Move(id, from.X + ((to.X - from.X) * fraction), from.Y + ((to.Y - from.Y) * fraction));
      }

      Release(id, to.X, to.Y);
    }

    public void Wait(int milliseconds) => time += TimeSpan.FromMilliseconds(milliseconds);

    // Each event takes 10 ms, as a real touch stream does.
    private void Send(long id, VectorTouchAction action, float x, float y, int wheelDelta = 0)
    {
      var target = new VectorGestureTarget(Viewport, Document, ViewSize, 1f, (elementId, picturePoint) => Selections.Add((elementId, picturePoint)));
      var at = time;
      time += TimeSpan.FromMilliseconds(10);
      Chain.Dispatch(new VectorTouch(id, action, new SKPoint(x, y), at, wheelDelta), target);
    }
  }
}
