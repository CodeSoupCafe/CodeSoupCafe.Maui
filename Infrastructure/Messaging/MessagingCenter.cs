namespace CodeSoupCafe.Maui.Infrastructure.Messaging
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  /// <summary>
  /// Drop-in replacement for Microsoft.Maui.Controls.MessagingCenter, which .NET MAUI made internal.
  /// Same publish/subscribe semantics: subscriptions are keyed by sender type, message name
  /// and argument type; subscribers are held weakly so they do not leak pages.
  /// </summary>
  public static class MessagingCenter
  {
    private sealed class Subscription
    {
      public Subscription(object subscriber, Delegate callback, object? source)
      {
        Subscriber = new WeakReference(subscriber);
        Callback = callback;
        Source = source;
      }

      public Delegate Callback { get; }
      public object? Source { get; }
      public WeakReference Subscriber { get; }
    }

    private static readonly object Gate = new object();
    private static readonly Dictionary<(Type Sender, string Message, Type? Args), List<Subscription>> Subscriptions =
      new Dictionary<(Type, string, Type?), List<Subscription>>();

    public static void Send<TSender>(TSender sender, string message) where TSender : class
    {
      if (sender == null) throw new ArgumentNullException(nameof(sender));

      InvokeCallbacks((typeof(TSender), message, null), sender, callback => ((Action<TSender>)callback)(sender));
    }

    public static void Send<TSender, TArgs>(TSender sender, string message, TArgs args) where TSender : class
    {
      if (sender == null) throw new ArgumentNullException(nameof(sender));

      InvokeCallbacks((typeof(TSender), message, typeof(TArgs)), sender, callback => ((Action<TSender, TArgs>)callback)(sender, args));
    }

    public static void Subscribe<TSender>(object subscriber, string message, Action<TSender> callback, TSender? source = null) where TSender : class
    {
      AddSubscription((typeof(TSender), message, null), subscriber, callback, source);
    }

    public static void Subscribe<TSender, TArgs>(object subscriber, string message, Action<TSender, TArgs> callback, TSender? source = null) where TSender : class
    {
      AddSubscription((typeof(TSender), message, typeof(TArgs)), subscriber, callback, source);
    }

    public static void Unsubscribe<TSender>(object subscriber, string message) where TSender : class
    {
      RemoveSubscriptions((typeof(TSender), message, null), subscriber);
    }

    public static void Unsubscribe<TSender, TArgs>(object subscriber, string message) where TSender : class
    {
      RemoveSubscriptions((typeof(TSender), message, typeof(TArgs)), subscriber);
    }

    private static void AddSubscription((Type, string, Type?) key, object subscriber, Delegate callback, object? source)
    {
      if (subscriber == null) throw new ArgumentNullException(nameof(subscriber));
      if (callback == null) throw new ArgumentNullException(nameof(callback));

      lock (Gate)
      {
        if (!Subscriptions.TryGetValue(key, out var list))
        {
          list = new List<Subscription>();
          Subscriptions[key] = list;
        }

        list.Add(new Subscription(subscriber, callback, source));
      }
    }

    private static void InvokeCallbacks((Type, string, Type?) key, object sender, Action<Delegate> invoke)
    {
      Subscription[] targets;

      lock (Gate)
      {
        if (!Subscriptions.TryGetValue(key, out var list))
          return;

        list.RemoveAll(s => !s.Subscriber.IsAlive);
        targets = list.Where(s => s.Source == null || ReferenceEquals(s.Source, sender)).ToArray();
      }

      foreach (var target in targets)
      {
        if (target.Subscriber.IsAlive)
          invoke(target.Callback);
      }
    }

    private static void RemoveSubscriptions((Type, string, Type?) key, object subscriber)
    {
      lock (Gate)
      {
        if (Subscriptions.TryGetValue(key, out var list))
          list.RemoveAll(s => !s.Subscriber.IsAlive || ReferenceEquals(s.Subscriber.Target, subscriber));
      }
    }
  }
}
