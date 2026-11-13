namespace CodeSoupCafe.Maui.Infrastructure.Views
{
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;
  using System;
  using System.Collections.Generic;

  public class SubscribedContentView : ContentView, IDisposable
  {
    protected List<IDisposable> subscriptions = new List<IDisposable>();

    public virtual void OnAppearing()
    {
      CreateSubscriptions();
    }

    public virtual void OnDisappearing()
    {
      ClearSubscriptions();
    }

    protected virtual void CreateSubscriptions()
    {
    }

    protected void ClearSubscriptions()
    {
      subscriptions?.ForEach(x => x.Dispose());
      subscriptions?.Clear();
    }

    #region IDisposable Support

    private bool disposedValue = false;

    protected virtual void Dispose(bool disposing)
    {
      if (!disposedValue)
      {
        if (disposing)
        {
          ClearSubscriptions();
        }

        disposedValue = true;
      }
    }

    public void Dispose()
    {
      Dispose(true);
    }

    #endregion IDisposable Support
  }
}