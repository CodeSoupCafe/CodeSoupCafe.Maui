namespace CodeSoupCafe.A2UI.Core.Surfaces;

using System.Runtime.ExceptionServices;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>One edited data path in a save: its value at the save, and whether it is view state such as a canvas viewport.</summary>
public sealed record SurfaceEdit(string Path, JsonNode? Value, bool IsViewState);

/// <summary>One debounced save for one surface: each user edit and commit restarts one delay, then the app's save runs once.</summary>
public sealed class SurfaceAutoSave : IAsyncDisposable
{
  private readonly Func<Surface, IReadOnlyList<SurfaceEdit>, CancellationToken, Task> save;
  private readonly TimeSpan delay;
  private readonly ILogger logger;
  private readonly ITimer timer;
  private readonly SemaphoreSlim saveGate = new(1, 1);
  private readonly object sync = new();

  // Each path edited since the last save; true while every write to it was view state.
  private readonly Dictionary<string, bool> pendingPaths = new(StringComparer.Ordinal);
  private readonly HashSet<string> pendingEditors = new(StringComparer.Ordinal);
  private bool isDisposed;

  public SurfaceAutoSave(Surface surface, Func<Surface, IReadOnlyList<SurfaceEdit>, CancellationToken, Task> save, TimeSpan delay, TimeProvider? timeProvider = null, ILogger? logger = null)
  {
    ArgumentNullException.ThrowIfNull(surface);
    ArgumentNullException.ThrowIfNull(save);
    ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(delay, TimeSpan.Zero);
    Surface = surface;
    this.save = save;
    this.delay = delay;
    this.logger = logger ?? NullLogger.Instance;
    timer = (timeProvider ?? TimeProvider.System).CreateTimer(state => _ = SaveAsync(CancellationToken.None), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    surface.UserValueWritten += OnUserValueWritten;
    surface.ValueCommitted += OnValueCommitted;
  }

  public Surface Surface { get; }

  /// <summary>True while edits wait for their save.</summary>
  public bool HasPendingEdits
  {
    get
    {
      lock (sync)
      {
        return pendingPaths.Count > 0;
      }
    }
  }

  /// <summary>Saves now when edits wait, for example when the chat closes or the app goes to the background. A failed save throws.</summary>
  public async Task FlushAsync(CancellationToken cancellationToken = default)
  {
    if (await SaveAsync(cancellationToken) is { } failure)
    {
      ExceptionDispatchInfo.Throw(failure);
    }
  }

  /// <summary>Stops listening, then saves the edits that wait. A failed save throws, because no later save can run.</summary>
  public async ValueTask DisposeAsync()
  {
    lock (sync)
    {
      if (isDisposed)
      {
        return;
      }

      isDisposed = true;
      timer.Dispose();
    }

    Surface.UserValueWritten -= OnUserValueWritten;
    Surface.ValueCommitted -= OnValueCommitted;

    // The gate is not disposed, because a timer save that already started may still wait on it.
    if (await SaveAsync(CancellationToken.None) is { } failure)
    {
      ExceptionDispatchInfo.Throw(failure);
    }
  }

  private void OnUserValueWritten(object? sender, UserValueWrittenEventArgs edit)
  {
    lock (sync)
    {
      if (isDisposed)
      {
        logger.LogError("[A2UI] An edit of {Path} on surface {SurfaceId} came after its auto-save stopped", edit.Path, Surface.SurfaceId);
        return;
      }

      pendingPaths[edit.Path] = pendingPaths.TryGetValue(edit.Path, out var isViewState) ? isViewState && edit.IsViewState : edit.IsViewState;
      if (edit.EditorKey is { } editorKey)
      {
        pendingEditors.Add(editorKey);
        Surface.SetSaveState([editorKey], SurfaceSaveState.Saving);
      }

      timer.Change(delay, Timeout.InfiniteTimeSpan);
    }
  }

  // A commit follows its edits, so it only restarts the delay.
  private void OnValueCommitted(object? sender, ValueCommittedEventArgs commit) => Restart();

  private void Restart()
  {
    lock (sync)
    {
      if (!isDisposed && pendingPaths.Count > 0)
      {
        timer.Change(delay, Timeout.InfiniteTimeSpan);
      }
    }
  }

  // One save at a time. Returns the failure, or null when the save ran or nothing waited.
  private async Task<Exception?> SaveAsync(CancellationToken cancellationToken)
  {
    try
    {
      await saveGate.WaitAsync(cancellationToken);
    }
    catch (OperationCanceledException)
    {
      return null;
    }

    try
    {
      KeyValuePair<string, bool>[] paths;
      string[] editors;
      lock (sync)
      {
        if (!isDisposed)
        {
          timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }

        if (pendingPaths.Count == 0)
        {
          return null;
        }

        paths = pendingPaths.ToArray();
        editors = pendingEditors.ToArray();
        pendingPaths.Clear();
        pendingEditors.Clear();
      }

      var edits = paths
        .OrderBy(path => path.Key, StringComparer.Ordinal)
        .Select(path => new SurfaceEdit(path.Key, Surface.DataModel.Get(path.Key), path.Value))
        .ToArray();
      try
      {
        await save(Surface, edits, cancellationToken);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
        // The caller stopped the save, so the edits wait and the delay starts again.
        Requeue(paths, editors, SurfaceSaveState.Saving);
        return null;
      }
      catch (Exception exception)
      {
        logger.LogError(exception, "[A2UI] Saving the edits of surface {SurfaceId} failed", Surface.SurfaceId);
        Requeue(paths, editors, SurfaceSaveState.NotSaved);
        return exception;
      }

      // An instance that edited again during the save still shows Saving.
      lock (sync)
      {
        Surface.SetSaveState(editors.Where(editor => !pendingEditors.Contains(editor)), SurfaceSaveState.Saved);
      }

      return null;
    }
    finally
    {
      saveGate.Release();
    }
  }

  // The edits wait for the next edit or flush; a stopped save also starts the delay again.
  private void Requeue(KeyValuePair<string, bool>[] paths, string[] editors, SurfaceSaveState state)
  {
    lock (sync)
    {
      foreach (var (path, isViewState) in paths)
      {
        pendingPaths[path] = pendingPaths.TryGetValue(path, out var newer) ? newer && isViewState : isViewState;
      }

      pendingEditors.UnionWith(editors);
      Surface.SetSaveState(editors, state);
      if (state == SurfaceSaveState.Saving && !isDisposed)
      {
        timer.Change(delay, Timeout.InfiniteTimeSpan);
      }
    }
  }
}
