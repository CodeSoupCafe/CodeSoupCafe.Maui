using CodeSoupCafe.Maui.Drawing;
using SkiaSharp;

namespace CodeSoupCafe.Maui.Tests.Drawing;

public class TapZoomGestureRecognizerTests
{
  private static readonly TapZoomSettings Settings = new(TimeSpan.FromMilliseconds(300), Radius: 24, Slop: 12, ScalePerUnit: 1.01f);
  private static readonly SKPoint Origin = new(100, 100);

  private static TimeSpan At(int milliseconds) => TimeSpan.FromMilliseconds(milliseconds);

  // Press and release at the origin with no slide, in draw mode unless told otherwise.
  private static TapZoomGestureRecognizer AfterTap(bool drawsOnTap = true)
  {
    var recognizer = new TapZoomGestureRecognizer(Settings);
    recognizer.Press(1, Origin, At(0), drawsOnTap).ForwardCurrent.Should().BeTrue();
    recognizer.Release(1, At(50)).ForwardCurrent.Should().BeTrue();
    return recognizer;
  }

  [Fact]
  public void SecondPressInsideWindowAndRadius_IsHeld()
  {
    var recognizer = AfterTap();

    var result = recognizer.Press(2, new SKPoint(105, 102), At(200), true);

    result.Should().Be(TapZoomResult.Hold);
  }

  [Fact]
  public void SlideUpAfterSecondPress_UndoesTheDotAndZoomsIn()
  {
    var recognizer = AfterTap();
    recognizer.Press(2, Origin, At(200), true);

    var result = recognizer.Move(2, new SKPoint(102, 80));

    result.UndoFirstTap.Should().BeTrue("the first tap drew a dot");
    result.Scale.Should().BeGreaterThan(1);
    result.Pivot.Should().Be(Origin);
    result.ForwardCurrent.Should().BeFalse();
  }

  [Fact]
  public void SlideDownAfterSecondPress_ZoomsOut()
  {
    var recognizer = AfterTap();
    recognizer.Press(2, Origin, At(200), true);

    var result = recognizer.Move(2, new SKPoint(100, 130));

    result.Scale.Should().BeLessThan(1);
  }

  [Fact]
  public void FirstTapInMoveMode_DoesNotUndo()
  {
    var recognizer = AfterTap(drawsOnTap: false);
    recognizer.Press(2, Origin, At(200), false);

    var result = recognizer.Move(2, new SKPoint(100, 60));

    result.UndoFirstTap.Should().BeFalse();
    result.IsZoom.Should().BeTrue();
  }

  [Fact]
  public void LaterMoves_ScaleByTheTotalSinceThePress()
  {
    var recognizer = AfterTap();
    recognizer.Press(2, Origin, At(200), true);
    recognizer.Move(2, new SKPoint(100, 80));

    var result = recognizer.Move(2, new SKPoint(100, 70));

    result.UndoFirstTap.Should().BeFalse("undo runs once");
    result.Scale.Should().BeApproximately(MathF.Pow(1.01f, 30), 0.0001f);
  }

  [Fact]
  public void SlideBackToThePress_IsStillAZoomAtScaleOne()
  {
    var recognizer = AfterTap();
    recognizer.Press(2, Origin, At(200), true);
    recognizer.Move(2, new SKPoint(100, 80));

    var result = recognizer.Move(2, Origin);

    result.IsZoom.Should().BeTrue("the caller must reset to the start matrix");
    result.Scale.Should().BeApproximately(1, 0.0001f);
  }

  [Fact]
  public void IsZooming_StaysOnForOtherPointersAndEndsOnRelease()
  {
    var recognizer = AfterTap();
    recognizer.Press(2, Origin, At(200), true);
    recognizer.IsZooming.Should().BeFalse("armed is not zooming yet");

    recognizer.Move(2, new SKPoint(100, 80));
    recognizer.Move(7, new SKPoint(10, 10));
    recognizer.IsZooming.Should().BeTrue("a move from another pointer does not end the slide");

    recognizer.Release(2, At(600));
    recognizer.IsZooming.Should().BeFalse();
  }

  [Fact]
  public void ReleaseAfterZoom_IsSwallowed()
  {
    var recognizer = AfterTap();
    recognizer.Press(2, Origin, At(200), true);
    recognizer.Move(2, new SKPoint(100, 80));

    var result = recognizer.Release(2, At(600));

    result.Should().Be(TapZoomResult.Hold);
  }

  [Fact]
  public void SecondPressAfterTheWindow_IsForwarded()
  {
    var recognizer = AfterTap();

    var result = recognizer.Press(2, Origin, At(400), true);

    result.Should().Be(TapZoomResult.Forward);
  }

  [Fact]
  public void SecondPressOutsideTheRadius_IsForwarded()
  {
    var recognizer = AfterTap();

    var result = recognizer.Press(2, new SKPoint(140, 100), At(200), true);

    result.Should().Be(TapZoomResult.Forward);
  }

  [Fact]
  public void SidewaysSlideAfterSecondPress_ReplaysThePressAndForwards()
  {
    var recognizer = AfterTap();
    recognizer.Press(2, Origin, At(200), true);

    var result = recognizer.Move(2, new SKPoint(130, 104));

    result.ReplayPress.Should().Be(Origin);
    result.ForwardCurrent.Should().BeTrue();
    result.UndoFirstTap.Should().BeFalse();
    result.IsZoom.Should().BeFalse();
  }

  [Fact]
  public void SmallMoveWhileArmed_StaysHeld()
  {
    var recognizer = AfterTap();
    recognizer.Press(2, Origin, At(200), true);

    recognizer.Move(2, new SKPoint(104, 96)).Should().Be(TapZoomResult.Hold);
  }

  [Fact]
  public void DoubleTapWithNoSlide_ReplaysPressAndRelease()
  {
    var recognizer = AfterTap();
    recognizer.Press(2, Origin, At(200), true);

    var result = recognizer.Release(2, At(250));

    result.ReplayPress.Should().Be(Origin);
    result.ReplayId.Should().Be(2);
    result.ReplayRelease.Should().BeTrue();
    result.ForwardCurrent.Should().BeFalse();
  }

  [Fact]
  public void SecondFingerWhileArmed_ReplaysTheHeldPressAndForwards()
  {
    var recognizer = AfterTap();
    recognizer.Press(2, Origin, At(200), true);

    var result = recognizer.Press(3, new SKPoint(300, 300), At(250), true);

    result.ReplayPress.Should().Be(Origin);
    result.ReplayId.Should().Be(2, "the held press belongs to the first finger");
    result.ForwardCurrent.Should().BeTrue();
    recognizer.Move(2, new SKPoint(100, 50)).Should().Be(TapZoomResult.Forward);
  }

  [Fact]
  public void SecondFingerWhileZooming_ReplaysTheHeldFingerWhereItIsNow()
  {
    var recognizer = AfterTap();
    recognizer.Press(2, Origin, At(200), true);
    recognizer.Move(2, new SKPoint(120, 60));

    var result = recognizer.Press(3, new SKPoint(300, 300), At(300), true);

    result.ReplayPress.Should().Be(new SKPoint(120, 60), "the finger drifted sideways while zooming");
    result.ReplayId.Should().Be(2);
    result.ForwardCurrent.Should().BeTrue();
    recognizer.HasActivePointer.Should().BeTrue();
  }

  [Fact]
  public void SecondPressExactlyAtTheWindow_IsHeld()
  {
    var recognizer = AfterTap();

    recognizer.Press(2, Origin, At(350), true).Should().Be(TapZoomResult.Hold, "the release was at 50 ms and the window is 300 ms");
  }

  [Fact]
  public void ReleaseOfAnotherPointerWhileArmed_IsForwarded()
  {
    var recognizer = AfterTap();
    recognizer.Press(2, Origin, At(200), true);

    recognizer.Release(9, At(250)).Should().Be(TapZoomResult.Forward);
  }

  [Fact]
  public void CancelWhileZooming_StartsOver()
  {
    var recognizer = AfterTap();
    recognizer.Press(2, Origin, At(200), true);
    recognizer.Move(2, new SKPoint(100, 60));

    recognizer.Cancel().Should().Be(TapZoomResult.Forward);
    recognizer.HasActivePointer.Should().BeFalse();
    recognizer.Press(3, Origin, At(300), true).Should().Be(TapZoomResult.Forward);
  }

  [Fact]
  public void SidewaysSlideInMoveMode_PansWithoutUndo()
  {
    var recognizer = AfterTap(drawsOnTap: false);
    recognizer.Press(2, Origin, At(200), false);

    var result = recognizer.Move(2, new SKPoint(140, 100));

    result.ReplayPress.Should().Be(Origin);
    result.UndoFirstTap.Should().BeFalse();
    result.ForwardCurrent.Should().BeTrue();
  }

  [Fact]
  public void DraggedPress_IsNotATap()
  {
    var recognizer = new TapZoomGestureRecognizer(Settings);
    recognizer.Press(1, Origin, At(0), true);
    recognizer.Move(1, new SKPoint(100, 160));
    recognizer.Release(1, At(100));

    recognizer.Press(2, new SKPoint(100, 160), At(200), true).Should().Be(TapZoomResult.Forward);
  }

  [Fact]
  public void TwoFingerPress_IsNotATap()
  {
    var recognizer = new TapZoomGestureRecognizer(Settings);
    recognizer.Press(1, Origin, At(0), true);
    recognizer.Press(2, new SKPoint(200, 200), At(10), true);
    recognizer.Release(2, At(50));
    recognizer.Release(1, At(60));

    recognizer.Press(3, Origin, At(100), true).Should().Be(TapZoomResult.Forward);
  }

  [Fact]
  public void ExternalTap_ArmsWithoutUndo()
  {
    var recognizer = new TapZoomGestureRecognizer(Settings);
    recognizer.ArmFromExternalTap(Origin, At(0));
    recognizer.Press(1, new SKPoint(104, 100), At(150), true).Should().Be(TapZoomResult.Hold);

    var result = recognizer.Move(1, new SKPoint(104, 70));

    result.UndoFirstTap.Should().BeFalse("a backdrop tap draws nothing");
    result.Scale.Should().BeGreaterThan(1);
  }

  [Fact]
  public void Reset_DropsTheArmedTap()
  {
    var recognizer = new TapZoomGestureRecognizer(Settings);
    recognizer.ArmFromExternalTap(Origin, At(0));
    recognizer.Reset();

    recognizer.Press(1, Origin, At(100), true).Should().Be(TapZoomResult.Forward);
  }

  [Fact]
  public void Cancel_ForwardsAndStartsOver()
  {
    var recognizer = AfterTap();
    recognizer.Press(2, Origin, At(200), true);

    recognizer.Cancel().Should().Be(TapZoomResult.Forward);
    recognizer.Press(3, Origin, At(250), true).Should().Be(TapZoomResult.Forward);
  }
}
