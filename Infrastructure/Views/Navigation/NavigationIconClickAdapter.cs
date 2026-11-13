namespace CodeSoupCafe.Maui.Infrastructure.Views.Navigation
{
  using CodeSoupCafe.Maui.Infrastructure.Views.Navigation.Types;
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;

  public class NavigationIconClickMediator : IMediator
  {
    private readonly IPlayAudio audioPlayer;

    public NavigationIconClickMediator()
    {
      audioPlayer = DependencyService.Get<IPlayAudio>();
    }

    public void Execute()
    {
      audioPlayer.PlayKeyClick();
    }
  }
}