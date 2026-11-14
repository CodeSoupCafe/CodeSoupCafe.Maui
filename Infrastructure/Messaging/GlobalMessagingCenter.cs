namespace CodeSoupCafe.Maui.Infrastructure.Messaging
{
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;
  using Splat;
  using System;
  using ReactiveUI.Primitives;
  using ReactiveUI.Primitives.Disposables;
  using ReactiveUI.Primitives.Signals;

  public enum AppMessageStateType
  {
    ThreadMonitorState = 1 << 0,
    ImageLoadingState = 1 << 1,
    ParallaxScrollState = 1 << 2
  }

  public class GlobalBroadcaster
  {
    public static IDisposable Broadcast<TSender>(
      AppMessageStateType messageCenterType = AppMessageStateType.ThreadMonitorState,
      TSender? sender = null,
      TimeSpan? delay = null) where TSender : class
    {
      return Signal.Create<RxVoid>(x =>
      {
        x.OnNext(RxVoid.Default);
        return Scope.Create(() => { });
      })
      .Throttle(delay.HasValue ? delay.Value : TimeSpan.FromMilliseconds(189))
      .Subscribe(x =>
      {
        MainThread.BeginInvokeOnMainThread(() =>
        {
          try
          {
            MessagingCenter.Send(sender, messageCenterType.ToString());
          }
          catch (Exception ex)
          {
            LogHost.Default.Error(ex, ex.Message);
          }
        });

        // TODO: Change this into a before and after middleware factory based of sender type
        //if (!(sender is SetMoreMenuVisibility) ||
        //  sender is SetMoreMenuVisibility setMoreMenuVisibility &&
        //  !setMoreMenuVisibility.IsVisible)
        //  MessagingCenter.Send(new SetMoreMenuVisibility(), messageCenterType.ToString());
      });
    }

    public static IDisposable Subscribe<T>(
      object subscriber,
      AppMessageStateType messageCenterType = AppMessageStateType.ThreadMonitorState,
      Action<T>? callBackAction = null)
      where T : class
    {
      MessagingCenter.Subscribe(subscriber,
        messageCenterType.ToString(),
        callBackAction!);

      return Scope.Create(() => MessagingCenter.Unsubscribe<T>(subscriber, messageCenterType.ToString()));
    }
  }

  public class GlobalMessage
  {
    public dynamic Arguments { get; set; }
    public AppMessageStateType MessageCenterType { get; set; }

    public dynamic Subscriber { get; set; }
  }

  public enum ImageLoadingType
  {
    NotLoading = 0,
    IsLoading = 1,
    ForceRedraw = 2
  }

  public class ImageLoadingState
  {
    public ImageLoadingState(ImageLoadingType state)
    {
      LoadingState = state;
    }

    public ImageLoadingType LoadingState { get; set; }
    public AppMessageStateType Type { get; set; }
  }
}