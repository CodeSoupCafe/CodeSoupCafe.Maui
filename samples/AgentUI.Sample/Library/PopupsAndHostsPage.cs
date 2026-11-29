namespace AgentUI.Sample.Library;

using System.Globalization;
using System.Security.Cryptography;
using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;
using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Drawing;
using CodeSoupCafe.Maui.Graphics;

/// <summary>BusyPopup around real work, ReflectionTextView with its intro, and TabSwipeHost (Android).</summary>
public sealed class PopupsAndHostsPage : ShowcasePage
{
  private const int HashRounds = 200_000;
  private const double ReflectionHeight = 120;
  private const double SwipeAreaHeight = 140;

  private readonly Label busyResult = new();
  private readonly Label swipeResult = new();
  private int swipePosition;

  public PopupsAndHostsPage()
    : base(SampleStrings.PopupsPageTitle)
  {
    busyResult.Text = SampleStrings.BusyIdle;
    swipeResult.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.SwipePositionFormat, swipePosition);
    SetSections(
      Section(SampleStrings.BusyTitle, SampleStrings.BusyDescription, new VerticalStackLayout { Spacing = 8, Children = { Action(SampleStrings.RunBusyButton, RunBusy), busyResult } }),
      Section(SampleStrings.ReflectionTitle, SampleStrings.ReflectionDescription, ReflectionDemo()),
      Section(SampleStrings.SwipeTitle, SampleStrings.SwipeDescription, SwipeDemo()));
  }

  // The popup stays while real work runs off the UI thread: many rounds of SHA-256.
  private async void RunBusy()
  {
    var digest = await BusyPopup.RunAsync(this, SampleStrings.BusyMessage, () => Task.Run(() =>
    {
      var data = new byte[32];
      for (var round = 0; round < HashRounds; round++)
      {
        data = SHA256.HashData(data);
      }

      return Convert.ToHexString(data)[..12];
    }));
    busyResult.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.BusyDoneFormat, digest);
  }

  private static View ReflectionDemo()
  {
    var banner = new ReflectionTextView { Text = SampleStrings.ReflectionText, MascotSource = CscIcons.Moon, HeightRequest = ReflectionHeight, WaitsForIntro = true };
    banner.Loaded += (_, _) => banner.PlayIntro();
    return new VerticalStackLayout { Spacing = 8, Children = { banner, Action(SampleStrings.PlayIntroButton, banner.PlayIntro) } };
  }

  private View SwipeDemo()
  {
    var host = new TabSwipeHost
    {
      HeightRequest = SwipeAreaHeight,
      Content = new Border { Content = new Label { Text = SampleStrings.SwipeAreaText, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center } },
      SwipeLeftCommand = new Command(() => MoveSwipe(1)),
      SwipeRightCommand = new Command(() => MoveSwipe(-1)),
    };
    return new VerticalStackLayout { Spacing = 8, Children = { host, swipeResult } };
  }

  private void MoveSwipe(int step)
  {
    swipePosition += step;
    swipeResult.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.SwipePositionFormat, swipePosition);
  }
}
