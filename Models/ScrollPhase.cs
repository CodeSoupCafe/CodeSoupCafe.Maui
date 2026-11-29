namespace CodeSoupCafe.Maui.Models;

/// <summary>The phases of one scroll gesture: Moving at the first event, FastScroll once when the gesture is a fling, Settled when the list stops.</summary>
public enum ScrollPhase
{
  Moving = 1,
  Settled = 2,
  FastScroll = 3,
}
