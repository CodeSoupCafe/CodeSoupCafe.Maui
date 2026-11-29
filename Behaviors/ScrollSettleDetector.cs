namespace CodeSoupCafe.Maui.Behaviors;

/// <summary>Tells when a list has really stopped: one poll per gesture compares the offset across ticks, not across Scrolled events. A fling stays moving until the list has been slow for a while. The poll stops at the settle.</summary>
internal sealed class ScrollSettleDetector
{
  /// <summary>Below this movement per tick, a normal gesture counts as stopped. Any visible movement keeps the gate closed.</summary>
  internal const double SettleThresholdPixels = 1.0;

  /// <summary>Quiet ticks in a row (about 240 ms) that settle a normal gesture.</summary>
  internal const int QuietTicksToSettle = 3;

  /// <summary>Above this movement per tick (about 1750 px/s), the gesture is a fling.</summary>
  internal const double FastScrollThresholdPixels = 140.0;

  /// <summary>After a fling, below this movement per tick (about 200 px/s) the list counts as slow.</summary>
  internal const double SlowThresholdPixels = 16.0;

  /// <summary>Slow ticks in a row (about 800 ms) that settle a gesture after a fling.</summary>
  internal const int SlowTicksAfterFastScroll = 10;

  internal static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(80);

  private readonly IDispatcher dispatcher;
  private readonly Action onScrollStarted;
  private readonly Action onFastScroll;
  private readonly Action onSettled;

  private double lastOffset;
  private double previousSampledOffset;
  private int quietTicks;
  private bool isFastScroll;
  private bool pollLoopRunning;
  private int generation;

  public ScrollSettleDetector(IDispatcher dispatcher, Action onScrollStarted, Action onFastScroll, Action onSettled)
  {
    this.dispatcher = dispatcher;
    this.onScrollStarted = onScrollStarted;
    this.onFastScroll = onFastScroll;
    this.onSettled = onSettled;
  }

  public bool IsMoving => pollLoopRunning;

  /// <summary>Feed every Scrolled event. It records the offset; the first event of a gesture starts the poll.</summary>
  public void OnScrolled(double offset)
  {
    lastOffset = offset;
    if (pollLoopRunning)
    {
      return;
    }

    previousSampledOffset = offset;
    quietTicks = 0;
    isFastScroll = false;
    pollLoopRunning = true;
    var myGeneration = ++generation;

    // State is set first, so a re-entrant OnScrolled from the callback does not start a second poll.
    onScrollStarted();
    dispatcher.StartTimer(PollInterval, () => Poll(myGeneration));
  }

  /// <summary>Drops the poll without a settle, so a settle never lands on a view that is gone.</summary>
  public void Stop()
  {
    generation++;
    pollLoopRunning = false;
  }

  private bool Poll(int myGeneration)
  {
    if (myGeneration != generation)
    {
      return false;
    }

    var delta = Math.Abs(lastOffset - previousSampledOffset);
    previousSampledOffset = lastOffset;

    if (delta > FastScrollThresholdPixels && !isFastScroll)
    {
      isFastScroll = true;
      quietTicks = 0;
      onFastScroll();

      // The callback may call Stop().
      if (myGeneration != generation)
      {
        return false;
      }
    }

    var threshold = isFastScroll ? SlowThresholdPixels : SettleThresholdPixels;
    var ticksToSettle = isFastScroll ? SlowTicksAfterFastScroll : QuietTicksToSettle;

    if (delta >= threshold)
    {
      quietTicks = 0;
      return true;
    }

    // Several quiet ticks in a row, so one slow sample in a fling does not settle early.
    quietTicks++;
    if (quietTicks < ticksToSettle)
    {
      return true;
    }

    pollLoopRunning = false;
    onSettled();
    return false;
  }
}
