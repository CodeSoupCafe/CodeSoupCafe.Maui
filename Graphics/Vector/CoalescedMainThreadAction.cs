namespace CodeSoupCafe.Maui.Graphics.Vector;

/// <summary>Runs an action once per main-thread turn. A request while a run is pending joins it. Requests may come from any thread.</summary>
internal sealed class CoalescedMainThreadAction(IDispatcher? mainDispatcher, Action action)
{
  private int isPending;

  public void Request()
  {
    if (Interlocked.Exchange(ref isPending, 1) == 1)
    {
      return;
    }

    if (mainDispatcher is null)
    {
      Run();
    }
    else if (!mainDispatcher.Dispatch(Run))
    {
      Interlocked.Exchange(ref isPending, 0);
    }
  }

  private void Run()
  {
    Interlocked.Exchange(ref isPending, 0);
    action();
  }
}
