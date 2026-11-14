using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.Graphics;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class NavigationLinkOrderWatcherTests
{
  [Fact]
  public void PinChange_WithNoDispatcher_RebuildsAtOnce()
  {
    var rebuilds = 0;
    var link = new NavigationLink { Title = "Voice" };
    var watcher = new NavigationLinkOrderWatcher(() => rebuilds++, () => null);
    watcher.Watch([link]);

    link.IsPinned = true;

    rebuilds.Should().Be(1);
  }

  [Fact]
  public void PinAndOrderChange_GiveOneRebuildOnTheUiThread()
  {
    var rebuilds = 0;
    var dispatcher = new QueuedDispatcher();
    var link = new NavigationLink { Title = "Voice" };
    var watcher = new NavigationLinkOrderWatcher(() => rebuilds++, () => dispatcher);
    watcher.Watch([link]);

    link.PinOrder = 4;
    link.IsPinned = true;
    rebuilds.Should().Be(0);
    dispatcher.RunAll();

    rebuilds.Should().Be(1);
  }

  [Fact]
  public void OtherChanges_DoNotRebuild()
  {
    var rebuilds = 0;
    var link = new NavigationLink { Title = "Voice" };
    var watcher = new NavigationLinkOrderWatcher(() => rebuilds++, () => null);
    watcher.Watch([link]);

    link.Title = "Speech";
    link.IsSelected = true;

    rebuilds.Should().Be(0);
  }

  [Fact]
  public void Unwatch_LetsGoOfTheLinks()
  {
    var rebuilds = 0;
    var link = new NavigationLink { Title = "Voice" };
    var watcher = new NavigationLinkOrderWatcher(() => rebuilds++, () => null);
    watcher.Watch([link]);

    watcher.Unwatch();
    link.IsPinned = true;

    rebuilds.Should().Be(0);
    watcher.IsWatching.Should().BeFalse();
  }

  [Fact]
  public void LinkListedTwice_IsWatchedOnce()
  {
    var rebuilds = 0;
    var link = new NavigationLink { Title = "Voice" };
    var watcher = new NavigationLinkOrderWatcher(() => rebuilds++, () => null);

    watcher.Watch([link, link]);
    link.IsPinned = true;

    rebuilds.Should().Be(1);
  }

  [Fact]
  public void WatchAgain_DropsTheOldLinks()
  {
    var rebuilds = 0;
    var old = new NavigationLink { Title = "Voice" };
    var current = new NavigationLink { Title = "Data" };
    var watcher = new NavigationLinkOrderWatcher(() => rebuilds++, () => null);
    watcher.Watch([old]);

    watcher.Watch([current]);
    old.IsPinned = true;

    rebuilds.Should().Be(0);
  }

  [Theory]
  [InlineData(5, 5, true)]
  [InlineData(0, 0, true)]
  [InlineData(28, 28, true)]
  [InlineData(-1, 5, false)]
  [InlineData(5, 29, false)]
  public void PinTap_IsInsideThePinBounds(double x, double y, bool expected)
  {
    NavigationMenuItem.IsInside(new Point(x, y), 28, 28).Should().Be(expected);
  }

  [Fact]
  public void TapWithNoPosition_IsNotOnThePin()
  {
    NavigationMenuItem.IsInside(null, 28, 28).Should().BeFalse();
  }

  private sealed class QueuedDispatcher : IDispatcher
  {
    private readonly Queue<Action> queue = new();

    public bool IsDispatchRequired => true;

    public bool Dispatch(Action action)
    {
      queue.Enqueue(action);
      return true;
    }

    public bool DispatchDelayed(TimeSpan delay, Action action) => Dispatch(action);

    public IDispatcherTimer CreateTimer() => throw new NotSupportedException();

    public void RunAll()
    {
      while (queue.TryDequeue(out var action))
      {
        action();
      }
    }
  }
}
