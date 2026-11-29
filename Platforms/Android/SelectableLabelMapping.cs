namespace CodeSoupCafe.Maui.Platforms.Android;

using System.Diagnostics;
using CodeSoupCafe.Maui.Controls;
using Microsoft.Extensions.Logging;
using global::Android.Runtime;
using global::Android.Views;
using global::Android.Widget;
using Microsoft.Maui.Handlers;
using AView = global::Android.Views.View;

/// <summary>A <see cref="SelectableLabel"/> gets a selectable TextView. With an app menu, the system toolbar stays empty and the label reports the selection and its end; the system text actions show in the app menu instead.</summary>
public static class SelectableLabelMapping
{
  public static void Register() =>
    LabelHandler.Mapper.AppendToMapping(nameof(SelectableLabel), (handler, view) =>
    {
      if (view is not SelectableLabel { IsTextSelectable: true } label || handler.PlatformView is not TextView textView)
      {
        return;
      }

      textView.SetTextIsSelectable(true);
      // With no app menu, the system toolbar shows its own rows.
      var reporter = SelectableLabel.HasSelectionMenu(handler.MauiContext?.Services) ? new SelectionReporter(label, textView) : null;
      if (reporter is not null)
      {
        textView.CustomSelectionActionModeCallback = reporter;
        label.ClearSelectionRequested += reporter.OnClearSelectionRequested;
        label.SelectAllRequested += reporter.OnSelectAllRequested;
        if (textView.IsAttachedToWindow)
        {
          reporter.WatchScrolls();
        }
      }

      textView.ViewAttachedToWindow += OnAttachedToWindow;
      textView.ViewDetachedFromWindow += OnDetachedFromWindow;
      label.HandlerChanging += OnHandlerChanging;

      // A recycled cell can come back with its selection controller off; toggling enabled turns it on again.
      void OnAttachedToWindow(object? sender, AView.ViewAttachedToWindowEventArgs e)
      {
        textView.Enabled = false;
        textView.Enabled = label.IsEnabled;
        reporter?.WatchScrolls();
      }

      void OnDetachedFromWindow(object? sender, AView.ViewDetachedFromWindowEventArgs e) => reporter?.Stop();

      // Any handler change retires this TextView, so nothing may keep the label and the view alive.
      void OnHandlerChanging(object? sender, HandlerChangingEventArgs e)
      {
        if (reporter is not null)
        {
          reporter.Stop();
          textView.CustomSelectionActionModeCallback = null;
          label.ClearSelectionRequested -= reporter.OnClearSelectionRequested;
          label.SelectAllRequested -= reporter.OnSelectAllRequested;
        }

        textView.ViewAttachedToWindow -= OnAttachedToWindow;
        textView.ViewDetachedFromWindow -= OnDetachedFromWindow;
        label.HandlerChanging -= OnHandlerChanging;
      }
    });

  /// <summary>Keeps the selection handles but no system menu rows. A selection reaches the label once, after the handles stop moving.</summary>
  [Register("com.codesoupcafe.maui.SelectionReporter")]
  private sealed class SelectionReporter : Java.Lang.Object, ActionMode.ICallback
  {
    // A handle drag changes the selection every frame; the menu waits until the selection holds still this long.
    private const long SelectionSettleMilliseconds = 250;

    private readonly SelectableLabel label;
    private readonly TextView textView;
    private readonly Java.Lang.Runnable reportRunnable;
    private ViewTreeObserver? watchedObserver;
    private int lastReportedStart = -1;
    private int lastReportedEnd = -1;
    private bool isEndingSelection;

    public SelectionReporter(SelectableLabel label, TextView textView)
    {
      this.label = label;
      this.textView = textView;
      reportRunnable = new Java.Lang.Runnable(Report);
    }

    public bool OnCreateActionMode(ActionMode? mode, IMenu? menu)
    {
      menu?.Clear();
      return true;
    }

    // Prepare runs on every selection change during a drag, so it only restarts the settle wait.
    public bool OnPrepareActionMode(ActionMode? mode, IMenu? menu)
    {
      menu?.Clear();
      ScheduleReport();
      return true;
    }

    public bool OnActionItemClicked(ActionMode? mode, IMenuItem? item) => false;

    // The selection ended, for example after a tap elsewhere; its menu goes with it.
    public void OnDestroyActionMode(ActionMode? mode)
    {
      textView.RemoveCallbacks(reportRunnable);
      lastReportedStart = -1;
      lastReportedEnd = -1;
      isEndingSelection = true;
      try
      {
        label.RaiseSelectionCleared();
      }
      finally
      {
        isEndingSelection = false;
      }
    }

    public void OnClearSelectionRequested(object? sender, EventArgs e)
    {
      // The selection mode is already ending; clearing focus inside its own teardown would end it twice.
      if (isEndingSelection)
      {
        return;
      }

      // Dropping focus ends the selection mode and takes the handles with it.
      textView.RemoveCallbacks(reportRunnable);
      textView.ClearFocus();
      lastReportedStart = -1;
      lastReportedEnd = -1;
    }

    // The TextView's own select all keeps the selection mode and its handles; the new range reports like any other.
    public void OnSelectAllRequested(object? sender, EventArgs e)
    {
      textView.OnTextContextMenuItem(global::Android.Resource.Id.SelectAll);
      ScheduleReport();
    }

    public void WatchScrolls()
    {
      StopWatchingScrolls();
      watchedObserver = textView.ViewTreeObserver;
      if (watchedObserver is { IsAlive: true })
      {
        watchedObserver.ScrollChanged += OnScrollChanged;
      }
    }

    public void Stop()
    {
      textView.RemoveCallbacks(reportRunnable);
      StopWatchingScrolls();
    }

    private void StopWatchingScrolls()
    {
      if (watchedObserver is { IsAlive: true })
      {
        watchedObserver.ScrollChanged -= OnScrollChanged;
      }

      watchedObserver = null;
    }

    // The page scrolled under an open menu; once the scroll stops, the same selection reports again at its new place.
    private void OnScrollChanged(object? sender, EventArgs e)
    {
      if (!label.IsSelectionMenuOpen)
      {
        return;
      }

      lastReportedStart = -1;
      lastReportedEnd = -1;
      ScheduleReport();
    }

    private void ScheduleReport()
    {
      textView.RemoveCallbacks(reportRunnable);
      textView.PostDelayed(reportRunnable, SelectionSettleMilliseconds);
    }

    private void Report()
    {
      if (textView.TextFormatted is not { } text)
      {
        return;
      }

      var length = text.Length();
      var start = Math.Min(textView.SelectionStart, textView.SelectionEnd);
      var end = Math.Max(textView.SelectionStart, textView.SelectionEnd);
      if (start < 0 || end <= start || end > length)
      {
        return;
      }

      // The same selection must not reopen a menu the user closed.
      if (start == lastReportedStart && end == lastReportedEnd)
      {
        return;
      }

      lastReportedStart = start;
      lastReportedEnd = end;
      var started = Stopwatch.GetTimestamp();
      var selectedText = TextBetween(text, start, end);
      SelectableLabel.Logger?.LogInformation(
        "SelectionReporter: read {SelectedLength} of {TextLength} characters in {Milliseconds:F1} ms",
        end - start,
        length,
        Stopwatch.GetElapsedTime(started).TotalMilliseconds);
      label.RaiseTextSelected(selectedText, start, SelectionStartPosition(start), SelectionEndPosition(start, end));
    }

    // Copies only the selected range across JNI, never the whole document.
    private static string TextBetween(Java.Lang.ICharSequence text, int start, int end) =>
      text.SubSequenceFormatted(start, end)?.ToString() ?? string.Empty;

    // Under the line of the selection start, where Android shows its own toolbar; in device-independent units.
    private Point SelectionStartPosition(int start)
    {
      var density = textView.Context?.Resources?.DisplayMetrics?.Density ?? 1;
      if (textView.Layout is not { } layout)
      {
        return new Point(0, textView.Height / density);
      }

      var line = layout.GetLineForOffset(start);
      var x = layout.GetPrimaryHorizontal(start) + textView.TotalPaddingLeft;
      var y = layout.GetLineBottom(line) + textView.TotalPaddingTop;
      return new Point(x / density, y / density);
    }

    // Under the last selected character, for the bubble. A selection that ends at a line break ends at that line's right edge.
    private Point SelectionEndPosition(int start, int end)
    {
      var density = textView.Context?.Resources?.DisplayMetrics?.Density ?? 1;
      if (textView.Layout is not { } layout)
      {
        return new Point(textView.Width / density, textView.Height / density);
      }

      var line = layout.GetLineForOffset(Math.Max(start, end - 1));
      var x = layout.GetLineForOffset(end) == line ? layout.GetPrimaryHorizontal(end) : layout.GetLineRight(line);
      var y = layout.GetLineBottom(line) + textView.TotalPaddingTop;
      return new Point((x + textView.TotalPaddingLeft) / density, y / density);
    }
  }
}
