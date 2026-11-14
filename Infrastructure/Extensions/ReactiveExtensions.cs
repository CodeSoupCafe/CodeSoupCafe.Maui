using System;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace CodeSoupCafe.Maui.Infrastructure.Extensions
{
  public static class ReactiveExtensions
  {
    public static TimeSpan DefaultDelayInMilliseconds = TimeSpan.FromMilliseconds(80);

    public static IDisposable Debounce(this Action<RxVoid> action, TimeSpan? timeDelay = null)
    {
      return Signal.Create<RxVoid>(x =>
      {
        x.OnNext(RxVoid.Default);
        return Scope.Create(() => { });
      })
      .DistinctUntilChanged()
      .Throttle(timeDelay ?? DefaultDelayInMilliseconds)
      .Subscribe(action);
    }
  }
}
