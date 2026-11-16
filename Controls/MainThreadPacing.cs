namespace CodeSoupCafe.Maui.Controls;

/// <summary>Runs main-thread work at a moment that lets the screen draw first.</summary>
internal static class MainThreadPacing
{
  /// <summary>Runs the action after the next frame is drawn, so a change made now shows before the action starts.</summary>
  public static void AfterNextFrame(IDispatcher dispatcher, Action action)
  {
#if ANDROID
    // A frame callback runs before that frame draws, so the action is posted to run after the draw.
    global::Android.Views.Choreographer.Instance!.PostFrameCallback(new FrameCallback(() => dispatcher.Dispatch(action)));
#elif IOS || MACCATALYST
    // The display link runs one time at the next frame, then the action is posted behind it.
    global::CoreAnimation.CADisplayLink? displayLink = null;
    displayLink = global::CoreAnimation.CADisplayLink.Create(() =>
    {
      displayLink!.Invalidate();
      dispatcher.Dispatch(action);
    });
    displayLink.AddToRunLoop(global::Foundation.NSRunLoop.Main, global::Foundation.NSRunLoopMode.Common);
#else
    dispatcher.Dispatch(action);
#endif
  }

  /// <summary>Runs the action when the main thread has no input, frame, or other message to handle. Call it from the main thread.</summary>
  public static void WhenIdle(IDispatcher dispatcher, Action action)
  {
#if ANDROID
    global::Android.OS.Looper.MyQueue().AddIdleHandler(new IdleHandler(action));
#else
    // No idle signal here, so the action waits for a drawn frame. Input runs between two actions.
    AfterNextFrame(dispatcher, action);
#endif
  }

#if ANDROID
  private sealed class FrameCallback(Action action) : global::Java.Lang.Object, global::Android.Views.Choreographer.IFrameCallback
  {
    public void DoFrame(long frameTimeNanos) => action();
  }

  private sealed class IdleHandler(Action action) : global::Java.Lang.Object, global::Android.OS.MessageQueue.IIdleHandler
  {
    // False removes the handler, so the action runs one time.
    public bool QueueIdle()
    {
      action();
      return false;
    }
  }
#endif
}
