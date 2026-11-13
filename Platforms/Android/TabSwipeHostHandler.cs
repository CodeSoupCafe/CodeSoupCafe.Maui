namespace CodeSoupCafe.Maui.Platforms.Android;

using CodeSoupCafe.Maui.Controls;
using global::Android.Content;
using global::Android.Widget;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using AndroidView = global::Android.Views.View;
using MotionEvent = global::Android.Views.MotionEvent;
using MotionEventActions = global::Android.Views.MotionEventActions;
using ViewGroup = global::Android.Views.ViewGroup;
using ViewStates = global::Android.Views.ViewStates;

/// <summary>Builds a <see cref="TabSwipeHost"/> on a view group that sees every touch of its children.</summary>
public class TabSwipeHostHandler : ContentViewHandler
{
  protected override ContentViewGroup CreatePlatformView() =>
    new TabSwipeViewGroup(Context) { CrossPlatformLayout = VirtualView };
}

/// <summary>Watches every drag in dispatch, before a child can hide it from MAUI's recognizers, and never consumes it.</summary>
public class TabSwipeViewGroup : ContentViewGroup
{
  private float downRawX;
  private float downRawY;
  private bool isTracking;

  public TabSwipeViewGroup(Context context)
    : base(context)
  {
  }

  public override bool DispatchTouchEvent(MotionEvent? motionEvent)
  {
    var handled = base.DispatchTouchEvent(motionEvent);
    if (motionEvent is null)
    {
      return handled;
    }

    switch (motionEvent.ActionMasked)
    {
      case MotionEventActions.Down:
        downRawX = motionEvent.RawX;
        downRawY = motionEvent.RawY;
        // A text box or a sideways scroller owns its horizontal drags.
        isTracking = !OwnsHorizontalDrag(this, (int)downRawX, (int)downRawY);
        break;
      case MotionEventActions.Move:
        // A drag that a child claims during the touch owns it, sideways travel too.
        if (CrossPlatformLayout is TabSwipeHost { IsSwipeEnabled: false })
        {
          isTracking = false;
        }

        break;
      case MotionEventActions.PointerDown:
      case MotionEventActions.Cancel:
        isTracking = false;
        break;
      case MotionEventActions.Up:
        if (isTracking && CrossPlatformLayout is TabSwipeHost { IsSwipeEnabled: true } host)
        {
          host.OnDragEnded(
            Context.FromPixels(motionEvent.RawX - downRawX),
            Context.FromPixels(motionEvent.RawY - downRawY));
        }

        isTracking = false;
        break;
    }

    return handled;
  }

  /// <summary>True when a visible text box, or a view that can scroll sideways, sits under the screen point.</summary>
  private static bool OwnsHorizontalDrag(ViewGroup group, int rawX, int rawY)
  {
    for (var index = group.ChildCount - 1; index >= 0; index--)
    {
      var child = group.GetChildAt(index);
      if (child is null || child.Visibility != ViewStates.Visible || !Contains(child, rawX, rawY))
      {
        continue;
      }

      if (child is EditText || child.CanScrollHorizontally(1) || child.CanScrollHorizontally(-1))
      {
        return true;
      }

      if (child is ViewGroup childGroup && OwnsHorizontalDrag(childGroup, rawX, rawY))
      {
        return true;
      }
    }

    return false;
  }

  private static bool Contains(AndroidView view, int rawX, int rawY)
  {
    var location = new int[2];
    view.GetLocationOnScreen(location);
    return rawX >= location[0] && rawX < location[0] + view.Width
      && rawY >= location[1] && rawY < location[1] + view.Height;
  }
}
