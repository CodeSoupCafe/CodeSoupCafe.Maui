namespace CodeSoupCafe.Maui.Behaviors;

using CodeSoupCafe.Maui.Models;

/// <summary>Starts the heavy loads of list rows a few at a time: held while the list moves or a page read runs, then in visual order, at most half the visible rows at once, one new start per stagger tick. Each row's load gets its own token, cancelled when the row leaves the screen or the list goes away. UI thread only.</summary>
internal sealed class LoadPacer
{
  /// <summary>The share of visible rows that may load at once.</summary>
  internal const double VisibleShare = 0.5;

  /// <summary>The wait between two starts.</summary>
  internal static readonly TimeSpan StaggerInterval = TimeSpan.FromMilliseconds(80);

  private readonly IDispatcher dispatcher;
  private readonly List<PendingLoad> waiting = [];
  private readonly Dictionary<object, PendingLoad> inFlight = new(ReferenceEqualityComparer.Instance);
  private bool isHeld;
  private bool isPaging;
  private bool isStaggering;
  private int visibleCount;

  public LoadPacer(IDispatcher dispatcher)
  {
    this.dispatcher = dispatcher;
  }

  public int WaitingCount => waiting.Count;

  public int InFlightCount => inFlight.Count;

  /// <summary>Queues one row's load. The same row (by reference) that is already waiting or loading is not queued again; the caller gets its task.</summary>
  public Task Request(object item, Func<CancellationToken, Task> load)
  {
    if (inFlight.TryGetValue(item, out var running))
    {
      return running.Completion.Task;
    }

    var queued = waiting.Find(pending => ReferenceEquals(pending.Item, item));
    if (queued is not null)
    {
      return queued.Completion.Task;
    }

    var entry = new PendingLoad(item, load);
    waiting.Add(entry);
    Pump();
    return entry.Completion.Task;
  }

  /// <summary>The list moves: nothing new starts until the settle.</summary>
  public void Hold() => isHeld = true;

  /// <summary>The list settled: rows that left the screen are dropped, or cancelled if they were loading, and the rest are put in visual order. Nothing starts until Resume, so a paging command can run first.</summary>
  public void Settle(VisibleRange range, Func<object, int> indexOf)
  {
    isHeld = true;
    var isRangeKnown = range.FirstIndex >= 0 && range.LastIndex >= range.FirstIndex;
    visibleCount = isRangeKnown ? range.LastIndex - range.FirstIndex + 1 : 0;
    if (!isRangeKnown)
    {
      return;
    }

    foreach (var pending in waiting.Concat(inFlight.Values))
    {
      pending.Index = indexOf(pending.Item);
    }

    // A row with an unknown index stays and goes last; ties keep their request order.
    foreach (var dropped in waiting.Where(pending => IsOutside(pending, range)))
    {
      dropped.Completion.TrySetCanceled();
    }

    waiting.RemoveAll(pending => pending.Completion.Task.IsCanceled);
    var ordered = waiting.OrderBy(OrderIndex).ToList();
    waiting.Clear();
    waiting.AddRange(ordered);

    // A snapshot, because a cancel can finish the load inline, and Finish edits the in-flight set.
    foreach (var running in inFlight.Values.Where(pending => IsOutside(pending, range)).ToList())
    {
      running.Cancellation.Cancel();
    }
  }

  /// <summary>The settle is done: the rows on screen start, unless a page read runs.</summary>
  public void Resume()
  {
    isHeld = false;
    Pump();
  }

  /// <summary>A page read started: no new load starts until the page is in. A running load goes on to its end and keeps its token.</summary>
  public void BeginPaging() => isPaging = true;

  /// <summary>The page is in: the waiting rows start.</summary>
  public void EndPaging()
  {
    isPaging = false;
    Pump();
  }

  /// <summary>Unload or detach: every waiting and running load is cancelled for its caller, and running loads see their token cancel. The pacer is done after this.</summary>
  public void Stop()
  {
    isHeld = true;
    foreach (var pending in waiting.Concat(inFlight.Values).ToList())
    {
      pending.Cancellation.Cancel();
      pending.Completion.TrySetCanceled();
    }

    waiting.Clear();
    inFlight.Clear();
  }

  private static bool IsOutside(PendingLoad pending, VisibleRange range) =>
    pending.Index >= 0 && (pending.Index < range.FirstIndex || pending.Index > range.LastIndex);

  private static int OrderIndex(PendingLoad pending) => pending.Index < 0 ? int.MaxValue : pending.Index;

  // With no settle yet, the rows asked for so far stand in for the visible rows.
  private int Cap
  {
    get
    {
      var rows = visibleCount > 0 ? visibleCount : waiting.Count + inFlight.Count;
      return Math.Max(1, (int)Math.Ceiling(VisibleShare * rows));
    }
  }

  private void Pump()
  {
    if (isHeld || isPaging || isStaggering || waiting.Count == 0 || inFlight.Count >= Cap)
    {
      return;
    }

    var next = waiting[0];
    waiting.RemoveAt(0);
    inFlight[next.Item] = next;

    // The stagger is armed before the start, so a load that finishes at once cannot start the next row in the same call. The timer runs once.
    isStaggering = true;
    dispatcher.StartTimer(StaggerInterval, () =>
    {
      isStaggering = false;
      Pump();
      return false;
    });
    Start(next);
  }

  private void Start(PendingLoad pending)
  {
    Task task;
    try
    {
      task = pending.Load(pending.Cancellation.Token);
    }
    catch (Exception exception)
    {
      task = Task.FromException(exception);
    }

    // Synchronous, so a test sees the finish at once; the dispatcher hops back to the UI thread on a device.
    task.ContinueWith(
      completed => dispatcher.Dispatch(() => Finish(pending, completed)),
      CancellationToken.None,
      TaskContinuationOptions.ExecuteSynchronously,
      TaskScheduler.Default);
  }

  private void Finish(PendingLoad pending, Task completed)
  {
    inFlight.Remove(pending.Item);

    // The run is over, so nothing registers on the token any more.
    pending.Cancellation.Dispose();
    if (completed.IsCanceled)
    {
      pending.Completion.TrySetCanceled();
    }
    else if (completed.IsFaulted)
    {
      pending.Completion.TrySetException(completed.Exception!.InnerExceptions);
    }
    else
    {
      pending.Completion.TrySetResult();
    }

    Pump();
  }

  private sealed class PendingLoad(object item, Func<CancellationToken, Task> load)
  {
    public object Item { get; } = item;

    public Func<CancellationToken, Task> Load { get; } = load;

    public TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public CancellationTokenSource Cancellation { get; } = new();

    public int Index { get; set; } = -1;
  }
}
