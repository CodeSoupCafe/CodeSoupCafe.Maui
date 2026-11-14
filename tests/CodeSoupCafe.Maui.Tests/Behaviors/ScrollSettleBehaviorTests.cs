using CodeSoupCafe.Maui.Behaviors;
using CodeSoupCafe.Maui.Models;
using ReactiveUI.Primitives;

namespace CodeSoupCafe.Maui.Tests.Behaviors;

public class ScrollSettleBehaviorTests
{
  private const int ItemCount = 50;

  private readonly ManualDispatcher dispatcher = new();
  private readonly CollectionView list = new() { ItemsSource = Enumerable.Range(0, ItemCount).ToList() };
  private readonly ScrollSettleBehavior behavior;
  private readonly List<ScrollPhase> phases = [];
  private int newerLoads;
  private int olderLoads;

  public ScrollSettleBehaviorTests()
  {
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

  // One tick sees the last movement, then two quiet ticks confirm the settle.
  private void Settle() => dispatcher.Tick(3);

  [Fact]
  public void OneGesture_RaisesOneMovingAndOneSettled()
  {
    Scroll(100, 20, 28);
    Scroll(400, 22, 30);
    Scroll(900, 24, 32);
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
    Scroll(300, 21, 29);
    dispatcher.Tick();
    Scroll(500, 22, 30);
    dispatcher.Tick();

    phases.Should().Equal(ScrollPhase.Moving);
    behavior.IsMoving.Should().BeTrue();
  }

  [Fact]
  public void SettleNearTheFirstItem_RunsLoadNewerOnce()
  {
    Scroll(200, 10, 18);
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
}
