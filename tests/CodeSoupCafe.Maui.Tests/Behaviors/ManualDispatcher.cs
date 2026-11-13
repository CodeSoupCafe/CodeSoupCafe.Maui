namespace CodeSoupCafe.Maui.Tests.Behaviors;

/// <summary>A dispatcher whose timers tick only when the test calls Tick.</summary>
internal sealed class ManualDispatcher : IDispatcher
{
  private readonly List<ManualTimer> timers = [];

  public bool IsDispatchRequired => false;

  public int RunningTimerCount => timers.Count(timer => timer.IsRunning);

  public bool Dispatch(Action action)
  {
    action();
    return true;
  }

  public bool DispatchDelayed(TimeSpan delay, Action action)
  {
    action();
    return true;
  }

  public IDispatcherTimer CreateTimer()
  {
    var timer = new ManualTimer();
    timers.Add(timer);
    return timer;
  }

  public void Tick(int count = 1)
  {
    for (var i = 0; i < count; i++)
    {
      foreach (var timer in timers.Where(timer => timer.IsRunning).ToList())
      {
        timer.Fire();
      }
    }
  }

  private sealed class ManualTimer : IDispatcherTimer
  {
    public TimeSpan Interval { get; set; }

    public bool IsRepeating { get; set; }

    public bool IsRunning { get; private set; }

    public event EventHandler? Tick;

    public void Start() => IsRunning = true;

    public void Stop() => IsRunning = false;

    public void Fire() => Tick?.Invoke(this, EventArgs.Empty);
  }
}
