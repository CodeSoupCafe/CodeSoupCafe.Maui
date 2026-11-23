namespace CodeSoupCafe.Maui.Tests;

/// <summary>A test dispatcher for controls that need one when they are created. Work runs at once on the calling thread; timers never fire.</summary>
public sealed class InlineDispatcher : IDispatcher
{
  private static readonly object Sync = new();
  private static bool isInstalled;

  public bool IsDispatchRequired => false;

  /// <summary>Makes this the dispatcher of every thread. Safe to call from every test.</summary>
  public static void Install()
  {
    lock (Sync)
    {
      if (isInstalled)
      {
        return;
      }

      DispatcherProvider.SetCurrent(new Provider());
      isInstalled = true;
    }
  }

  public bool Dispatch(Action action)
  {
    ArgumentNullException.ThrowIfNull(action);
    action();
    return true;
  }

  public bool DispatchDelayed(TimeSpan delay, Action action) => Dispatch(action);

  public IDispatcherTimer CreateTimer() => new IdleTimer();

  private sealed class Provider : IDispatcherProvider
  {
    private readonly InlineDispatcher dispatcher = new();

    public IDispatcher GetForCurrentThread() => dispatcher;
  }

  private sealed class IdleTimer : IDispatcherTimer
  {
    public event EventHandler? Tick
    {
      add { }
      remove { }
    }

    public TimeSpan Interval { get; set; }

    public bool IsRepeating { get; set; }

    public bool IsRunning { get; private set; }

    public void Start() => IsRunning = true;

    public void Stop() => IsRunning = false;
  }
}
