namespace CodeSoupCafe.Maui.Behaviors;

using System.Collections;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;
using System.Windows.Input;
using CodeSoupCafe.Maui.Models;

/// <summary>Tells when a list moves and when it settles. At a settle near an edge it runs the paging command once. Nothing should change the list while it moves.</summary>
public sealed class ScrollSettleBehavior : Behavior<ItemsView>
{
  private static readonly BindablePropertyKey IsMovingPropertyKey = BindableProperty.CreateReadOnly(
    nameof(IsMoving),
    typeof(bool),
    typeof(ScrollSettleBehavior),
    false);

  public static readonly BindableProperty IsMovingProperty = IsMovingPropertyKey.BindableProperty;

  public static readonly BindableProperty EdgeThresholdProperty = BindableProperty.Create(
    nameof(EdgeThreshold),
    typeof(int),
    typeof(ScrollSettleBehavior),
    5);

  public static readonly BindableProperty LoadNewerCommandProperty = BindableProperty.Create(
    nameof(LoadNewerCommand),
    typeof(ICommand),
    typeof(ScrollSettleBehavior));

  public static readonly BindableProperty LoadOlderCommandProperty = BindableProperty.Create(
    nameof(LoadOlderCommand),
    typeof(ICommand),
    typeof(ScrollSettleBehavior));

  private readonly Signal<ScrollPhase> phases = new();
  private readonly IDispatcher? dispatcherOverride;
  private ItemsView? itemsView;
  private ScrollSettleDetector? detector;
  private VisibleRange latestRange;

  public ScrollSettleBehavior()
  {
  }

  // Tests drive the poll with their own dispatcher.
  internal ScrollSettleBehavior(IDispatcher dispatcher)
  {
    dispatcherOverride = dispatcher;
  }

  /// <summary>One Moving and one Settled per gesture, on the UI thread.</summary>
  public IObservable<ScrollPhase> Phases => phases.AsObservable();

  /// <summary>True from the first Scrolled event of a gesture until the list settles.</summary>
  public bool IsMoving
  {
    get => (bool)GetValue(IsMovingProperty);
    private set => SetValue(IsMovingPropertyKey, value);
  }

  /// <summary>The visible range at the last settle. Load per-row data for this range only.</summary>
  public VisibleRange SettledRange { get; private set; }

  /// <summary>How many items from an edge a settle still counts as at that edge.</summary>
  public int EdgeThreshold
  {
    get => (int)GetValue(EdgeThresholdProperty);
    set => SetValue(EdgeThresholdProperty, value);
  }

  /// <summary>Runs once when the list settles near its first item.</summary>
  public ICommand? LoadNewerCommand
  {
    get => (ICommand?)GetValue(LoadNewerCommandProperty);
    set => SetValue(LoadNewerCommandProperty, value);
  }

  /// <summary>Runs once when the list settles near its last item.</summary>
  public ICommand? LoadOlderCommand
  {
    get => (ICommand?)GetValue(LoadOlderCommandProperty);
    set => SetValue(LoadOlderCommandProperty, value);
  }

  /// <summary>The gate of the nearest list up the tree that has one, for a view inside a list row.</summary>
  public static ScrollSettleBehavior? FindFor(Element element)
  {
    ArgumentNullException.ThrowIfNull(element);
    for (var current = element.Parent; current is not null; current = current.Parent)
    {
      if (current is ItemsView view && view.Behaviors.OfType<ScrollSettleBehavior>().FirstOrDefault() is { } behavior)
      {
        return behavior;
      }
    }

    return null;
  }

  protected override void OnAttachedTo(ItemsView bindable)
  {
    base.OnAttachedTo(bindable);
    itemsView = bindable;
    BindingContext = bindable.BindingContext;
    bindable.BindingContextChanged += OnViewBindingContextChanged;
    bindable.Scrolled += OnScrolled;
    bindable.Unloaded += OnViewUnloaded;
  }

  protected override void OnDetachingFrom(ItemsView bindable)
  {
    bindable.BindingContextChanged -= OnViewBindingContextChanged;
    bindable.Scrolled -= OnScrolled;
    bindable.Unloaded -= OnViewUnloaded;
    Stop();
    detector = null;
    itemsView = null;
    BindingContext = null;
    base.OnDetachingFrom(bindable);
  }

  // A behavior does not inherit the binding context of its view.
  private void OnViewBindingContextChanged(object? sender, EventArgs e) => BindingContext = itemsView?.BindingContext;

  private void OnViewUnloaded(object? sender, EventArgs e) => Stop();

  private void OnScrolled(object? sender, ItemsViewScrolledEventArgs e)
  {
    latestRange = new VisibleRange(e.FirstVisibleItemIndex, e.LastVisibleItemIndex);
    // A list moves on one axis, so the sum follows that axis.
    Detector.OnScrolled(e.VerticalOffset + e.HorizontalOffset);
  }

  private ScrollSettleDetector Detector => detector ??= new ScrollSettleDetector(
    dispatcherOverride ?? itemsView?.Dispatcher ?? throw new InvalidOperationException("The list has no dispatcher."),
    OnMoving,
    OnSettled);

  private void OnMoving()
  {
    IsMoving = true;
    phases.OnNext(ScrollPhase.Moving);
  }

  private void OnSettled()
  {
    IsMoving = false;
    SettledRange = latestRange;
    phases.OnNext(ScrollPhase.Settled);
    RunEdgeCommands(SettledRange);
  }

  // A settle that is still pending is dropped; no edge command runs.
  private void Stop()
  {
    detector?.Stop();
    IsMoving = false;
  }

  private void RunEdgeCommands(VisibleRange range)
  {
    // An empty or unlaid list reports -1 indexes; that is not an edge.
    var count = ItemCount(itemsView?.ItemsSource);
    if (count == 0 || range.FirstIndex < 0 || range.LastIndex < 0)
    {
      return;
    }

    if (range.FirstIndex <= EdgeThreshold)
    {
      Run(LoadNewerCommand);
    }

    if (range.LastIndex >= count - 1 - EdgeThreshold)
    {
      Run(LoadOlderCommand);
    }
  }

  private static int ItemCount(IEnumerable? itemsSource) => itemsSource switch
  {
    null => 0,
    ICollection collection => collection.Count,
    _ => itemsSource.Cast<object>().Count(),
  };

  private static void Run(ICommand? command)
  {
    if (command?.CanExecute(null) == true)
    {
      command.Execute(null);
    }
  }
}
