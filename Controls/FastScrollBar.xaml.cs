namespace CodeSoupCafe.Maui.Controls;

/// <summary>A fast scroll bar over a list's right edge. It reports a thumb fraction (0 = first row, 1 = last row) and shows the text the page gives it. It knows nothing about rows.</summary>
public partial class FastScrollBar : Grid
{
  private static readonly TimeSpan HideDelay = TimeSpan.FromSeconds(1.5);
  private const uint FadeMilliseconds = 150;

  private IDispatcherTimer? hideTimer;
  private double dragStartY;
  private bool isShown;

  public FastScrollBar()
  {
    InitializeComponent();
  }

  /// <summary>The user grabbed the thumb.</summary>
  public event EventHandler? DragStarted;

  /// <summary>The thumb moved under the finger. The value is the thumb fraction.</summary>
  public event EventHandler<double>? DragMoved;

  /// <summary>The user let go of the thumb. The value is the thumb fraction.</summary>
  public event EventHandler<double>? DragCompleted;

  public bool IsDragging { get; private set; }

  /// <summary>Shows the bar with the thumb at this fraction. The page calls it while the list scrolls.</summary>
  public void ShowAt(double fraction)
  {
    if (IsDragging) return;

    hideTimer?.Stop();
    PlaceThumb(Math.Clamp(fraction, 0, 1) * TravelHeight);
    FadeIn();
  }

  /// <summary>Hides the bar a short time after the list stops, unless a drag runs.</summary>
  public void HideSoon()
  {
    if (IsDragging || !IsVisible) return;

    hideTimer ??= CreateHideTimer();
    hideTimer.Stop();
    hideTimer.Start();
  }

  /// <summary>Sets the text in the bubble beside the thumb.</summary>
  public void SetBubbleText(string text) => keyLabel.Text = text;

  private double TravelHeight => Math.Max(0, touchStrip.Height - thumb.Height);

  private double FractionAt(double thumbY) => TravelHeight <= 0 ? 0 : thumbY / TravelHeight;

  private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
  {
    switch (e.StatusType)
    {
      case GestureStatus.Started:
        IsDragging = true;
        hideTimer?.Stop();
        FadeIn();
        dragStartY = thumb.TranslationY;
        keyBubble.IsVisible = true;
        DragStarted?.Invoke(this, EventArgs.Empty);
        DragMoved?.Invoke(this, FractionAt(dragStartY));
        break;

      case GestureStatus.Running when IsDragging:
        var thumbY = Math.Clamp(dragStartY + e.TotalY, 0, TravelHeight);
        PlaceThumb(thumbY);
        DragMoved?.Invoke(this, FractionAt(thumbY));
        break;

      case GestureStatus.Completed when IsDragging:
        EndDrag();
        DragCompleted?.Invoke(this, FractionAt(thumb.TranslationY));
        break;

      case GestureStatus.Canceled when IsDragging:
        EndDrag();
        break;
    }
  }

  private void EndDrag()
  {
    IsDragging = false;
    keyBubble.IsVisible = false;
    HideSoon();
  }

  private void PlaceThumb(double thumbY)
  {
    thumb.TranslationY = thumbY;
    var bubbleHeight = Math.Max(0, keyBubble.Height);
    var bubbleY = thumbY + ((thumb.Height - bubbleHeight) / 2);
    keyBubble.TranslationY = Math.Clamp(bubbleY, 0, Math.Max(0, Height - bubbleHeight));
  }

  // Scrolled fires on every frame, so the fade starts only once per showing.
  private void FadeIn()
  {
    if (isShown) return;

    isShown = true;
    IsVisible = true;
    this.CancelAnimations();
    _ = this.FadeToAsync(1, FadeMilliseconds);
  }

  private IDispatcherTimer CreateHideTimer()
  {
    var timer = Dispatcher.CreateTimer();
    timer.Interval = HideDelay;
    timer.IsRepeating = false;
    timer.Tick += OnHideTimerTick;
    return timer;
  }

  private async void OnHideTimerTick(object? sender, EventArgs e)
  {
    isShown = false;
    await this.FadeToAsync(0, FadeMilliseconds);
    if (!isShown) IsVisible = false;
  }
}
