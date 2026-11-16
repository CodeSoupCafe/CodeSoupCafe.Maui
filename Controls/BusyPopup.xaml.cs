namespace CodeSoupCafe.Maui.Controls;

using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;

/// <summary>Blocks the page with a spinner and a message while work runs. Use <see cref="RunAsync{TResult}"/>.</summary>
public partial class BusyPopup : Popup
{
  public BusyPopup(string message)
  {
    InitializeComponent();
    MessageLabel.Text = message;
  }

  /// <summary>Shows the popup on the page, runs the work, and closes the popup. Call it on the UI thread; a tap outside or the back button does not close it.</summary>
  public static async Task<TResult> RunAsync<TResult>(Page page, string message, Func<Task<TResult>> work)
  {
    ArgumentNullException.ThrowIfNull(page);
    ArgumentNullException.ThrowIfNull(work);

    var popup = new BusyPopup(message);
    var opened = new TaskCompletionSource();
    popup.Opened += (sender, eventArgs) => opened.TrySetResult();

    var shown = page.ShowPopupAsync(popup, new PopupOptions { CanBeDismissedByTappingOutsideOfPopup = false }, CancellationToken.None);

    // The work starts when the popup is on the screen; a failed show throws here.
    await await Task.WhenAny(opened.Task, shown);

    try
    {
      return await work();
    }
    finally
    {
      await popup.CloseAsync();
      await shown;
    }
  }
}
