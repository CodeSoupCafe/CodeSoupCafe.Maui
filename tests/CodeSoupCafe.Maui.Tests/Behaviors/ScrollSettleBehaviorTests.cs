using CodeSoupCafe.Maui.Behaviors;
using CodeSoupCafe.Maui.Models;
using ReactiveUI.Primitives;

namespace CodeSoupCafe.Maui.Tests.Behaviors;

public class ScrollSettleBehaviorTests
{
  private const int ItemCount = 50;

  private readonly ManualDispatcher dispatcher = new();
  // Boxed once: rows are matched by reference, as real row objects are.
  private readonly List<object> items = Enumerable.Range(0, ItemCount).Cast<object>().ToList();
  private readonly CollectionView list;
  private readonly ScrollSettleBehavior behavior;
  private readonly List<ScrollPhase> phases = [];
  private readonly List<int> startedLoads = [];
  private readonly Dictionary<int, CancellationToken> startedTokens = [];
  private int newerLoads;
  private int olderLoads;

  public ScrollSettleBehaviorTests()
  {
    list = new CollectionView { ItemsSource = items };
    behavior = new ScrollSettleBehavior(dispatcher)
    {
      EdgeThreshold = 5,
      LoadNewerCommand = new Command(() => newerLoads++),
      LoadOlderCommand = new Command(() => olderLoads++),
    };
    list.Behaviors.Add(behavior);
    behavior.Phases.Subscribe(phases.Add);
  }

  private void Scroll(double offset, int firstVisible, int lastVisible) =>
    list.SendScrolled(new ItemsViewScrolledEventArgs
    {
      VerticalOffset = offset,
      FirstVisibleItemIndex = firstVisible,
      LastVisibleItemIndex = lastVisible,
    });

  // One tick sees the last movement, then three quiet ticks confirm the settle.
  private void Settle() => dispatcher.Tick(4);

  // A load that never finishes on its own; the test completes it, and it follows its token like a real load.
  private TaskCompletionSource RequestPendingLoad(int item)
  {
    var completion = new TaskCompletionSource();
    behavior.RequestLoad(items[item], token =>
    {
      startedLoads.Add(item);
      startedTokens[item] = token;
      token.Register(() => completion.TrySetCanceled(token));
      return completion.Task;
    });
    return completion;
  }

  private Task RequestInstantLoad(int item) => behavior.RequestLoad(items[item], _ =>
  {
    startedLoads.Add(item);
    return Task.CompletedTask;
  });

  [Fact]
  public void OneGesture_RaisesOneMovingAndOneSettled()
  {
    Scroll(100, 20, 28);
    Scroll(130, 22, 30);
    Scroll(160, 24, 32);
    behavior.IsMoving.Should().BeTrue();

    Settle();

    phases.Should().Equal(ScrollPhase.Moving, ScrollPhase.Settled);
    behavior.IsMoving.Should().BeFalse();
    behavior.SettledRange.Should().Be(new VisibleRange(24, 32));
    dispatcher.RunningTimerCount.Should().Be(0, "nothing polls while the list is idle");
  }

  [Fact]
  public void StillMovingBetweenTicks_DoesNotSettle()
  {
    Scroll(100, 20, 28);
    dispatcher.Tick();
    Scroll(150, 21, 29);
    dispatcher.Tick();
    Scroll(200, 22, 30);
    dispatcher.Tick();

    phases.Should().Equal(ScrollPhase.Moving);
    behavior.IsMoving.Should().BeTrue();
  }

  [Fact]
  public void SlowDrag_KeepsTheGateClosed()
  {
    Scroll(100, 20, 28);
    dispatcher.Tick();
    Scroll(102, 20, 28);
    dispatcher.Tick();
    Scroll(104, 20, 28);
    dispatcher.Tick();
    Scroll(106, 20, 28);
    dispatcher.Tick();

    phases.Should().Equal(ScrollPhase.Moving);
    behavior.IsMoving.Should().BeTrue();
  }

  [Fact]
  public void TwoQuietTicks_DoNotSettle_ThreeDo()
  {
    Scroll(100, 20, 28);
    Scroll(130, 20, 28);

    dispatcher.Tick(3);
    behavior.IsMoving.Should().BeTrue();

    dispatcher.Tick();
    phases.Should().Equal(ScrollPhase.Moving, ScrollPhase.Settled);
  }

  [Fact]
  public void Fling_RaisesFastScroll_AndSettlesOnlyAfterTenSlowTicks()
  {
    Scroll(0, 0, 8);
    Scroll(500, 10, 18);

    dispatcher.Tick();
    phases.Should().Equal(ScrollPhase.Moving, ScrollPhase.FastScroll);

    dispatcher.Tick(9);
    behavior.IsMoving.Should().BeTrue("a fling stays moving until ten slow ticks pass");

    dispatcher.Tick();
    phases.Should().Equal(ScrollPhase.Moving, ScrollPhase.FastScroll, ScrollPhase.Settled);
    behavior.IsMoving.Should().BeFalse();
  }

  [Fact]
  public void SettleNearTheFirstItem_RunsLoadNewerOnce()
  {
    Scroll(80, 10, 18);
    Scroll(20, 2, 10);

    Settle();

    newerLoads.Should().Be(1);
    olderLoads.Should().Be(0);
  }

  [Fact]
  public void SettleNearTheLastItem_RunsLoadOlderOnce()
  {
    Scroll(5000, 40, 48);

    Settle();

    olderLoads.Should().Be(1);
    newerLoads.Should().Be(0);
  }

  [Fact]
  public void SettleInTheMiddle_RunsNoEdgeCommand()
  {
    Scroll(2000, 20, 28);

    Settle();

    newerLoads.Should().Be(0);
    olderLoads.Should().Be(0);
  }

  [Fact]
  public void TwoGesturesAtTheEdge_RunTheEdgeCommandOncePerSettle()
  {
    Scroll(5000, 40, 48);
    Settle();
    Scroll(5100, 41, 49);
    Settle();

    olderLoads.Should().Be(2);
    phases.Should().Equal(ScrollPhase.Moving, ScrollPhase.Settled, ScrollPhase.Moving, ScrollPhase.Settled);
  }

  [Fact]
  public void SettleWithUnknownIndexes_RunsNoEdgeCommand()
  {
    Scroll(10, -1, -1);

    Settle();

    newerLoads.Should().Be(0);
    olderLoads.Should().Be(0);
  }

  [Fact]
  public void EdgeCommandThatCannotExecute_DoesNotRun()
  {
    behavior.LoadOlderCommand = new Command(() => olderLoads++, () => false);
    Scroll(5000, 40, 48);

    Settle();

    olderLoads.Should().Be(0);
  }

  [Fact]
  public void DetachWhileMoving_DiscardsThePendingSettle()
  {
    Scroll(5000, 40, 48);

    list.Behaviors.Remove(behavior);
    Settle();

    phases.Should().Equal(ScrollPhase.Moving);
    olderLoads.Should().Be(0);
    behavior.IsMoving.Should().BeFalse();
  }

  [Fact]
  public void FindFor_RowInsideTheList_FindsTheListGate()
  {
    var row = new ContentView();
    list.AddLogicalChild(row);

    ScrollSettleBehavior.FindFor(row).Should().BeSameAs(behavior);
  }

  [Fact]
  public void RequestLoadWhileMoving_StartsAtTheSettle()
  {
    Scroll(100, 20, 29);
    Scroll(130, 20, 29);
    RequestPendingLoad(24);
    dispatcher.Tick(3);
    startedLoads.Should().BeEmpty("nothing loads while the list moves");

    dispatcher.Tick();

    startedLoads.Should().Equal(24);
  }

  [Fact]
  public void Settle_StartsRowsInVisualOrder_OnePerStaggerTick()
  {
    Scroll(100, 20, 29);
    Scroll(130, 20, 29);
    RequestPendingLoad(27);
    RequestPendingLoad(22);
    RequestPendingLoad(25);

    Settle();
    startedLoads.Should().Equal(22);

    dispatcher.Tick();
    startedLoads.Should().Equal(22, 25);

    dispatcher.Tick();
    startedLoads.Should().Equal(22, 25, 27);

    dispatcher.Tick();
    dispatcher.RunningTimerCount.Should().Be(0, "no stagger timer runs once the queue is empty");
  }

  [Fact]
  public void Settle_CapsLoadsAtHalfTheVisibleRows()
  {
    Scroll(100, 20, 29);
    Scroll(130, 20, 29);
    var completions = Enumerable.Range(20, 8).Select(RequestPendingLoad).ToList();

    Settle();
    dispatcher.Tick(10);

    startedLoads.Should().HaveCount(5, "ten visible rows allow five loads at once");

    completions[0].SetResult();
    startedLoads.Should().HaveCount(6, "a finished load frees a slot for the next row");
  }

  [Fact]
  public void RowThatLeftTheScreen_IsDroppedAtTheSettle()
  {
    Scroll(100, 20, 28);
    var offScreen = behavior.RequestLoad(items[5], _ =>
    {
      startedLoads.Add(5);
      return Task.CompletedTask;
    });
    RequestInstantLoad(24);

    Settle();

    offScreen.IsCanceled.Should().BeTrue();
    startedLoads.Should().Equal(24);
  }

  [Fact]
  public void SameRowRequestedTwice_LoadsOnce()
  {
    object row = items[20];
    var completion = new TaskCompletionSource();
    var first = behavior.RequestLoad(row, _ =>
    {
      startedLoads.Add(20);
      return completion.Task;
    });
    var second = behavior.RequestLoad(row, _ =>
    {
      startedLoads.Add(20);
      return Task.CompletedTask;
    });

    startedLoads.Should().Equal(20);
    second.Should().BeSameAs(first, "the second request shares the first load");
    second.IsCompleted.Should().BeFalse();
  }

  [Fact]
  public void SeveralInstantLoads_StillStartOnePerStaggerTick()
  {
    RequestInstantLoad(20);
    RequestInstantLoad(21);
    RequestInstantLoad(22);

    startedLoads.Should().Equal(20);

    dispatcher.Tick();
    startedLoads.Should().Equal(20, 21);

    dispatcher.Tick();
    startedLoads.Should().Equal(20, 21, 22);
  }

  [Fact]
  public void RowThatLeftTheScreenWhileLoading_SeesItsTokenCancel()
  {
    Scroll(100, 20, 28);
    Scroll(130, 20, 28);
    var load = behavior.RequestLoad(items[24], token =>
    {
      startedLoads.Add(24);
      startedTokens[24] = token;
      var completion = new TaskCompletionSource();
      token.Register(() => completion.TrySetCanceled(token));
      return completion.Task;
    });
    Settle();
    startedLoads.Should().Equal(24);
    startedTokens[24].IsCancellationRequested.Should().BeFalse();

    Scroll(3000, 40, 48);
    Scroll(3030, 40, 48);
    Settle();

    startedTokens[24].IsCancellationRequested.Should().BeTrue("the row left the screen while its load ran");
    load.IsCanceled.Should().BeTrue();
  }

  [Fact]
  public void CancelledRowsThatFinishInline_LetTheNextRowsStart()
  {
    Scroll(100, 20, 23);
    Scroll(130, 20, 23);
    RequestPendingLoad(20);
    RequestPendingLoad(21);
    Settle();
    dispatcher.Tick();
    startedLoads.Should().Equal(20, 21);

    Scroll(900, 30, 33);
    Scroll(930, 30, 33);
    RequestPendingLoad(31);
    RequestPendingLoad(32);
    Settle();
    dispatcher.Tick();

    startedTokens[20].IsCancellationRequested.Should().BeTrue();
    startedTokens[21].IsCancellationRequested.Should().BeTrue();
    startedLoads.Should().Equal(20, 21, 31, 32);
  }

  [Fact]
  public void RowStillOnScreenWhileLoading_KeepsItsToken()
  {
    Scroll(100, 20, 28);
    Scroll(130, 20, 28);
    RequestPendingLoad(24);
    Settle();

    Scroll(160, 21, 29);
    Scroll(190, 21, 29);
    Settle();

    startedTokens[24].IsCancellationRequested.Should().BeFalse();
  }

  [Fact]
  public void DetachWhileLoading_CancelsTheRunningToken()
  {
    Scroll(100, 20, 28);
    Scroll(130, 20, 28);
    RequestPendingLoad(24);
    Settle();

    list.Behaviors.Remove(behavior);

    startedTokens[24].IsCancellationRequested.Should().BeTrue();
  }

  [Fact]
  public void StopThenRequest_StartsAgainOnTheIdleList()
  {
    Scroll(100, 20, 28);
    RequestPendingLoad(24);

    list.Behaviors.Remove(behavior);
    list.Behaviors.Add(behavior);
    RequestInstantLoad(25);

    startedLoads.Should().Equal([25], "a stop drops the held rows and the next request is not held");
  }

  [Fact]
  public void IdleListWithNoSettleYet_PacesByTheRowsAskedFor()
  {
    RequestPendingLoad(0);
    RequestPendingLoad(1);
    RequestPendingLoad(2);
    RequestPendingLoad(3);

    startedLoads.Should().Equal(0);

    dispatcher.Tick();
    startedLoads.Should().Equal([0, 1], "four rows asked, so two may load at once");

    dispatcher.Tick(3);
    startedLoads.Should().Equal(0, 1);
  }

  [Fact]
  public void InstantLoads_CompleteTheCallerTask()
  {
    var task = RequestInstantLoad(20);

    task.IsCompletedSuccessfully.Should().BeTrue();
  }

  [Fact]
  public void FaultedLoad_FaultsTheCallerTask_AndFreesTheSlot()
  {
    var faulted = behavior.RequestLoad(items[20], _ => Task.FromException(new InvalidOperationException("boom")));
    RequestInstantLoad(21);

    faulted.IsFaulted.Should().BeTrue();
    dispatcher.Tick();
    startedLoads.Should().Equal(21);
  }

  [Fact]
  public void DetachWithWaitingLoads_CancelsThem()
  {
    Scroll(100, 20, 28);
    var waiting = behavior.RequestLoad(items[24], _ =>
    {
      startedLoads.Add(24);
      return Task.CompletedTask;
    });

    list.Behaviors.Remove(behavior);
    Settle();

    waiting.IsCanceled.Should().BeTrue();
    startedLoads.Should().BeEmpty();
  }
}
