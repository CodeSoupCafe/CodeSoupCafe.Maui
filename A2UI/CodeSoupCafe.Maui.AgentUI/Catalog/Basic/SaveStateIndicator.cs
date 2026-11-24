namespace CodeSoupCafe.Maui.AgentUI.Catalog.Basic;

using CodeSoupCafe.A2UI.Core.Surfaces;
using CodeSoupCafe.Maui.Infrastructure.Resources;

/// <summary>The save state of the user's edit, under the control: a small spinner while it saves, then "Saved" or "Not saved". Hidden before the first edit.</summary>
public sealed class SaveStateIndicator : HorizontalStackLayout
{
  private static readonly IReadOnlyDictionary<SurfaceSaveState, SaveStateLook> Looks = new Dictionary<SurfaceSaveState, SaveStateLook>
  {
    [SurfaceSaveState.None] = new(() => string.Empty, IsSpinning: false, BasicTheme.MutedLight, BasicTheme.MutedDark),
    [SurfaceSaveState.Saving] = new(() => string.Empty, IsSpinning: true, BasicTheme.MutedLight, BasicTheme.MutedDark),
    [SurfaceSaveState.Saved] = new(() => GlobalStrings.SaveStateSaved, IsSpinning: false, BasicTheme.MutedLight, BasicTheme.MutedDark),
    [SurfaceSaveState.NotSaved] = new(() => GlobalStrings.SaveStateNotSaved, IsSpinning: false, BasicTheme.ErrorLight, BasicTheme.ErrorDark),
  };

  public SaveStateIndicator()
  {
    Spacing = BasicTheme.Spacing / 2;
    IsVisible = false;
    Spinner.WidthRequest = BasicTheme.SaveSpinnerSize;
    Spinner.HeightRequest = BasicTheme.SaveSpinnerSize;
    Spinner.VerticalOptions = LayoutOptions.Center;
    Spinner.SetAppThemeColor(ActivityIndicator.ColorProperty, BasicTheme.MutedLight, BasicTheme.MutedDark);
    Caption.FontSize = BasicTheme.CaptionFontSize;
    Caption.VerticalOptions = LayoutOptions.Center;
    Children.Add(Spinner);
    Children.Add(Caption);
  }

  public ActivityIndicator Spinner { get; } = new();

  public Label Caption { get; } = new();

  public SurfaceSaveState State { get; private set; }

  public void Show(SurfaceSaveState state)
  {
    var look = Looks[state];
    State = state;
    IsVisible = state != SurfaceSaveState.None;
    Spinner.IsVisible = look.IsSpinning;
    Spinner.IsRunning = look.IsSpinning;
    Caption.Text = look.Text();
    Caption.IsVisible = !string.IsNullOrEmpty(Caption.Text);
    Caption.SetAppThemeColor(Label.TextColorProperty, look.Light, look.Dark);
    SemanticProperties.SetDescription(this, look.IsSpinning ? GlobalStrings.SaveStateSaving : Caption.Text);
  }

  private sealed record SaveStateLook(Func<string> Text, bool IsSpinning, Color Light, Color Dark);
}
