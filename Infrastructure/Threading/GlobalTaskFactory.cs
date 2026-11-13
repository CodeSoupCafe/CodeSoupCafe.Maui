namespace CodeSoupCafe.Maui.Infrastructure
{
  using CodeSoupCafe.Maui.Infrastructure.Threading;
  using System;
  using System.Threading;
  using System.Threading.Tasks;
  using System.Threading.Tasks.Schedulers;

  public class GlobalTaskFactory : IDisposable
  {
    private static readonly QueuedTaskScheduler NormalThreadQueue = new QueuedTaskScheduler();

    private static readonly TaskScheduler LowestThreadQueue =
      NormalThreadQueue.ActivateNewQueue((int)ThreadPriority.Lowest);

    private static readonly TaskScheduler HighestThreadQueue =
      NormalThreadQueue.ActivateNewQueue((int)ThreadPriority.Highest);

    private static readonly TaskScheduler AboveNormalThreadQueue =
      NormalThreadQueue.ActivateNewQueue((int)ThreadPriority.Highest);

    public static readonly TaskFactory AboveNormalFactory = new TaskFactory(
      CancellationToken.None, TaskCreationOptions.RunContinuationsAsynchronously,
      TaskContinuationOptions.AttachedToParent, AboveNormalThreadQueue);

    public static readonly TaskFactory NormalFactory = new TaskFactory(
      CancellationToken.None, TaskCreationOptions.RunContinuationsAsynchronously,
      TaskContinuationOptions.AttachedToParent, NormalThreadQueue);

    public static readonly TaskFactory HighestFactory = new TaskFactory(
      CancellationToken.None, TaskCreationOptions.RunContinuationsAsynchronously,
      TaskContinuationOptions.AttachedToParent, HighestThreadQueue);

    public static readonly TaskFactory LowestFactory = new TaskFactory(
      CancellationToken.None, TaskCreationOptions.RunContinuationsAsynchronously,
      TaskContinuationOptions.LongRunning, LowestThreadQueue);

    private bool disposedValue;

    public void Dispose()
    {
      Dispose(true);
    }

    public static Task ScheduleTask(Func<Task> task, CancellationToken cancelToken,
      ThreadPriority threadPriority = ThreadPriority.Normal)
    {
      return GetTaskFactory(threadPriority).StartNew(task, cancelToken).Unwrap();
    }

    //public static Task<T> ScheduleTask<T>(Func<Task<T>> task, CancellationToken cancelToken,
    //  ThreadPriority threadPriority = ThreadPriority.Normal)
    //{
    //  return GetTaskFactory(threadPriority).StartNew(task, cancelToken).Unwrap();
    //}

    //public static Task ScheduleTask(Action task, CancellationToken cancelToken,
    //  ThreadPriority threadPriority = ThreadPriority.Normal)
    //{
    //  return GetTaskFactory(threadPriority).StartNew(task, cancelToken);
    //}

    //public static void ScheduleTask<T>(Func<T> task, CancellationToken cancelToken,
    //  ThreadPriority threadPriority = ThreadPriority.Normal)
    //{
    //  GetTaskFactory(threadPriority).StartNew(task, cancelToken);
    //}

    protected virtual void Dispose(bool disposing)
    {
      if (!disposedValue)
      {
        if (disposing)
        {
          NormalThreadQueue.Dispose();
        }

        disposedValue = true;
      }
    }

    private static TaskFactory GetTaskFactory(ThreadPriority threadPriority)
    {
      switch (threadPriority)
      {
        case ThreadPriority.Highest:
          return HighestFactory;
        case ThreadPriority.AboveNormal:
          return AboveNormalFactory;
        case ThreadPriority.Normal:
        default:
          return NormalFactory;
        case ThreadPriority.Lowest:
          return LowestFactory;
      }
    }
  }
}