namespace CodeSoupCafe.Maui.AgentUI.Catalog.Basic;

using CodeSoupCafe.A2UI.Core.Binding;

/// <summary>The message of an input's first failed check, under the control. Hidden when every check passes or the failure has no message.</summary>
public sealed class CheckMessageLabel : Label
{
  // Each severity is a color pair; info uses the muted text color.
  private static readonly IReadOnlyDictionary<CheckSeverity, (Color Light, Color Dark)> SeverityColors = new Dictionary<CheckSeverity, (Color, Color)>
  {
    [CheckSeverity.Error] = (BasicTheme.ErrorLight, BasicTheme.ErrorDark),
    [CheckSeverity.Warning] = (BasicTheme.WarningLight, BasicTheme.WarningDark),
    [CheckSeverity.Info] = (BasicTheme.MutedLight, BasicTheme.MutedDark),
  };

  public CheckMessageLabel()
  {
    FontSize = BasicTheme.CaptionFontSize;
    IsVisible = false;
  }

  public void Show(CheckOutcome outcome)
  {
    var failure = outcome.ShownFailure;
    Text = failure?.Message;
    IsVisible = !string.IsNullOrEmpty(Text);
    var (light, dark) = SeverityColors[failure?.Severity ?? CheckSeverity.Error];
    this.SetAppThemeColor(TextColorProperty, light, dark);
  }
}
