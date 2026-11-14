namespace CodeSoupCafe.Maui.Platforms.Android;

using CodeSoupCafe.Maui.Controls;
using global::Android.Content;
using global::Android.Widget;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using AndroidX.DrawerLayout.Widget;
using AndroidView = global::Android.Views.View;
using GravityFlags = global::Android.Views.GravityFlags;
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
        if (CrossPlatformLayout is TabSwipeHost { ClaimsDrawerDrags: true })
        {
          ClaimFromOpenDrawer(this);
        }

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

  /// <summary>Asks the drawer that holds the view open to leave this touch alone. The flag lasts until the finger lifts. A view in a drawer's main content claims nothing.</summary>
  private static void ClaimFromOpenDrawer(AndroidView view)
  {
    var child = view;
    for (var parent = view.Parent; parent is AndroidView parentView; parent = parentView.Parent)
    {
      if (parentView is DrawerLayout drawer)
      {
        // IsDrawerOpen throws for the main content, so the side gravity is checked first.
        if (IsDrawerView(child) && drawer.IsDrawerOpen(child))
        {
          drawer.RequestDisallowInterceptTouchEvent(true);
        }

        return;
      }

      child = parentView;
    }
  }

  /// <summary>True for a drawer child that slides in from a side. The main content has no side gravity.</summary>
  private static bool IsDrawerView(AndroidView child) =>
    child.LayoutParameters is DrawerLayout.LayoutParams layoutParameters
      && (layoutParameters.Gravity & (int)GravityFlags.HorizontalGravityMask) is (int)GravityFlags.Left or (int)GravityFlags.Right;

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
