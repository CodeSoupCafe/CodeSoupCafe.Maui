namespace CodeSoupCafe.Maui.Infrastructure.Threading
{
  using Contracts;
  using System;
  using System.Collections.Concurrent;
  using System.Collections.Generic;
  using System.Globalization;
  using System.Reactive.Linq;
  using System.Reactive.Subjects;
  using System.Threading;
  using System.Threading.Tasks;
  using Utils;
  using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

  // PERF: Split tÏo individual loaders?
  public class QueuedTaskPrioritizer : IDataLoader, IDisposable
  {
    private readonly Subject<Action> dataTaskChanged =
      new Subject<Action>();

    private readonly Subject<bool> pausedStateChanged =
      new Subject<bool>();

    private readonly ConcurrentDictionary<string, Action> queuedActions = new ConcurrentDictionary<string, Action>();

    private readonly Subject<Action> uiTaskChanged =
      new Subject<Action>();

    private IDisposable dataTaskChangedSubscription;

    private readonly bool isPaused;

    private IDisposable pausedStateSubscription;

    private IDisposable uiTaskChangedSubscription;

    private readonly Lazy<ILogger> logger = new Lazy<ILogger>(() => GlobalServiceLocator.GetService<ILogger>());

    public QueuedTaskPrioritizer()
    {
      SetObservables();
    }

    public IObservable<Action> DataTaskChanged => dataTaskChanged.AsObservable();

    public IObservable<Action> UiTaskChanged => uiTaskChanged.AsObservable();

    public IObservable<bool> PausedStateChanged => pausedStateChanged.AsObservable();

    public void TriggerPausedState(bool pausedState = true)
    {
      //isPaused = pausedState;

      //if (isPaused) return;

      pausedStateChanged.OnNext(pausedState);
    }

    public void LoadData(
      Action workTask,
      CancellationToken cancelToken = new CancellationToken(),
      Action doneTask = null,
      ThreadPriority threadPriority = ThreadPriority.Lowest,
      bool isUiTask = false)
    {
      LoadData<object>(Utils.Random().ToString(CultureInfo.InvariantCulture), () =>
        {
          workTask.Invoke();
          return null;
        }, cancelToken, x => ProcessResult<object>(null, false, y => doneTask()), threadPriority,
        isUiTask);
    }

    public void LoadData<TOutput>(
      Func<Task<TOutput>> workTask,
      CancellationToken cancelToken = new CancellationToken(),
      Action<TOutput> doneTask = null,
      ThreadPriority threadPriority = ThreadPriority.Lowest,
      bool isUiTask = false)
    {
      LoadData(Utils.Random().ToString(CultureInfo.InvariantCulture), workTask, cancelToken, doneTask, threadPriority,
        isUiTask);
    }

    public void LoadData<TOutput>(
      Func<TOutput> workTask,
      CancellationToken cancelToken = new CancellationToken(),
      Action<TOutput> doneTask = null,
      ThreadPriority threadPriority = ThreadPriority.Lowest,
      bool isUiTask = false)
    {
      async Task WorkTaskWrapper()
      {
        var result = workTask();
        ProcessResult(result, isUiTask, doneTask);
      }

      queuedActions.AddOrUpdate(Utils.Random().ToString(CultureInfo.InvariantCulture),
        () => GlobalTaskFactory.ScheduleTask(WorkTaskWrapper, cancelToken, threadPriority),
        (key, newAction) => newAction);

      TriggerPausedState(false);
    }

    public void Dispose()
    {
      dataTaskChanged?.Dispose();
      dataTaskChangedSubscription?.Dispose();
      uiTaskChanged?.Dispose();
      uiTaskChangedSubscription?.Dispose();
      pausedStateChanged?.Dispose();
      pausedStateSubscription?.Dispose();
    }

    private void LoadData<TOutput>(
      string dataKey,
      Func<Task<TOutput>> workTask,
      CancellationToken cancelToken = new CancellationToken(),
      Action<TOutput> doneTask = null,
      ThreadPriority threadPriority = ThreadPriority.Lowest,
      bool isUiTask = false)
    {
      async Task WorkTaskWrapper()
      {
        var result = await workTask();
        ProcessResult(result, isUiTask, doneTask);
      }

      queuedActions.AddOrUpdate(dataKey,
        () => GlobalTaskFactory.ScheduleTask(WorkTaskWrapper, cancelToken, threadPriority),
        (key, newAction) => newAction);

      TriggerPausedState(false);
    }

    private void ProcessResult<TOutput>(TOutput result, bool isUiTask, Action<TOutput> doneTask = null)
    {
      (isUiTask ? uiTaskChanged : dataTaskChanged).OnNext(() => {
        doneTask?.Invoke(result);

        Interlocked.Decrement(ref lapsToComplete);
        //GlobalBroadcaster.Broadcast(MessageCenterType.ThreadMonitorUpdate, new ThreadStateChangeModel
        //{
        //  TaskCount = lapsToComplete
        //});
      });
    }

    protected void SetObservables()
    {
      SetDataLoaderSubscription();
      SetUiDataLoaderSubscription();
      SetPausedSubscription();
    }

    private void SetUiDataLoaderSubscription()
    {
      uiTaskChangedSubscription = UiTaskChanged
        .Buffer(TimeSpan.FromMilliseconds(Constants.UiDataLoaderBufferInMilliseconds))
        .Subscribe(ExecuteUiUpdates);
    }

    private void SetDataLoaderSubscription()
    {
      dataTaskChangedSubscription = DataTaskChanged
        .Buffer(TimeSpan.FromMilliseconds(Constants.DataLoaderBufferInMilliseconds))
        .Subscribe(ExecuteDataUpdates);
    }

    private void SetPausedSubscription()
    {
      pausedStateSubscription = PausedStateChanged
        .Throttle(TimeSpan.FromMilliseconds(Constants.UiDataLoaderPauseDelayInMilliseconds))
        .Subscribe(pausedState => ExecuteActions());
    }

    private static void ExecuteUiUpdates(IList<Action> results = null)
    {
      Device.BeginInvokeOnMainThread(() => results?.ForEach(result => result?.Invoke()));
    }

    private static void ExecuteDataUpdates(IList<Action> results = null)
    {
      if (results != null)
        Parallel.ForEach(results, result => result?.Invoke());
    }

    private static int lapsToComplete;

    private void ExecuteActions()
    {
      var dictionaryKeys = queuedActions.Keys;

      foreach (var key in dictionaryKeys)
      {
        if (isPaused) continue;

        Interlocked.Increment(ref lapsToComplete);
        //GlobalBroadcaster.Broadcast(MessageCenterType.ThreadMonitorUpdate, new ThreadStateChangeModel
        //{
        //  TaskCount = lapsToComplete
        //});

        if (queuedActions.TryRemove(key, out var action))
          action?.Invoke();
      }
    }
  }
}