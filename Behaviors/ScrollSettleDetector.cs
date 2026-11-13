namespace CodeSoupCafe.Maui.Behaviors;

/// <summary>Tells when a list has really stopped: one poll per gesture compares the offset across ticks, not across Scrolled events. The poll stops at the settle.</summary>
internal sealed class ScrollSettleDetector
{
  // Below this movement per tick, the list counts as stopped.
  private const double SettleThresholdPixels = 4.0;

  private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(80);

  private readonly IDispatcher dispatcher;
  private readonly Action onScrollStarted;
  private readonly Action onSettled;

  private double lastOffset;
  private double previousSampledOffset;
  private bool awaitingConfirmation;
  private bool pollLoopRunning;
  private int generation;

  public ScrollSettleDetector(IDispatcher dispatcher, Action onScrollStarted, Action onSettled)
  {
    this.dispatcher = dispatcher;
    this.onScrollStarted = onScrollStarted;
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
    awaitingConfirmation = false;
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
    if (delta >= SettleThresholdPixels)
    {
      awaitingConfirmation = false;
      return true;
    }

    // Two quiet ticks in a row, so one slow sample in a fling does not settle early.
    if (!awaitingConfirmation)
    {
      awaitingConfirmation = true;
      return true;
    }

    pollLoopRunning = false;
    onSettled();
    return false;
  }
}
