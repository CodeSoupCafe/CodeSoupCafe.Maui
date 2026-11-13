using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace CodeSoupCafe.Maui.Infrastructure.Views
{
  public class AdMobView : View
  {
    public static readonly BindableProperty AdUnitIdProperty = BindableProperty.Create(
           nameof(AdUnitId),
           typeof(string),
           typeof(AdMobView),
           string.Empty);

    public string AdUnitId
    {
      get => (string)GetValue(AdUnitIdProperty);
      set => SetValue(AdUnitIdProperty, value);
    }

    public static readonly BindableProperty SetAdStateProperty = BindableProperty.Create(
           nameof(SetAdState),
           typeof(bool),
           typeof(AdMobView),
           false);

    public bool SetAdState
    {
      get => (bool)GetValue(SetAdStateProperty);
      set => SetValue(SetAdStateProperty, value);
    }
  }
}