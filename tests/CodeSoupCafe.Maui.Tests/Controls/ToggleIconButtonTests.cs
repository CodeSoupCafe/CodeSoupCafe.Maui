using System.Windows.Input;
using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class ToggleIconButtonTests
{
  private sealed class ToggleIconButtonProbe : ToggleIconButton
  {
    public ICommand? TapCommand => CommandForTap;
  }

  [Fact]
  public void Off_TapRunsCommand()
  {
    var turnOn = new Command(() => { });
    var button = new ToggleIconButtonProbe { Command = turnOn, OffCommand = new Command(() => { }) };

    button.TapCommand.Should().BeSameAs(turnOn);
  }

  [Fact]
  public void On_TapRunsOffCommand()
  {
    var turnOff = new Command(() => { });
    var button = new ToggleIconButtonProbe { Command = new Command(() => { }), OffCommand = turnOff, IsOn = true };

    button.TapCommand.Should().BeSameAs(turnOff);
  }

  [Fact]
  public void On_WithoutOffCommand_TapRunsNothing()
  {
    var button = new ToggleIconButtonProbe { Command = new Command(() => { }), IsOn = true };

    button.TapCommand.Should().BeNull();
  }

  private sealed class MeasuredButton(Func<double> labelWidth) : ToggleIconButton
  {
    protected override double MeasureLabelWidth() => labelWidth();
  }

  [Fact]
  public void NoText_AddsNoWidth()
  {
    new MeasuredButton(() => 41).MeasureTextWidth().Should().Be(0);
  }

  [Fact]
  public void Text_AddsPaddingSpacingAndLabelBeyondTheIconOnlyWidth()
  {
    var button = new MeasuredButton(() => 41) { Text = "Title", MinimumWidthRequest = 42 };

    button.MeasureTextWidth().Should().Be(50);
  }

  [Fact]
  public void HiddenLabelMeasuresZero_KeepsTheLastRealWidth()
  {
    var labelWidth = 41.0;
    var button = new MeasuredButton(() => labelWidth) { Text = "Title", MinimumWidthRequest = 42 };
    button.MeasureTextWidth();

    labelWidth = 0;

    button.MeasureTextWidth().Should().Be(50);
  }

  [Fact]
  public void HiddenLabelNeverMeasured_TheShownLabelWidthIsKept()
  {
    var button = new MeasuredButton(() => 0) { Text = "Title", MinimumWidthRequest = 42 };
    button.MeasureTextWidth().Should().Be(9);

    button.RememberLabelWidth(41);

    button.MeasureTextWidth().Should().Be(50);
  }

  [Fact]
  public void TextShown_UsesTheTextPadding()
  {
    var button = new ToggleIconButton { Text = "Title" };

    button.IsTextShown = true;
    button.Padding.Should().Be(ToggleIconButton.TextPadding);

    button.IsTextShown = false;
    button.Padding.Should().Be(new Thickness(0));
  }

  [Fact]
  public void IsOn_SwapsTheOnAndOffStyles()
  {
    var resources = new ResourceDictionary
    {
      [ToggleIconButton.OnStyleKey] = new Style(typeof(ToggleIconButton)) { Setters = { new Setter { Property = VisualElement.OpacityProperty, Value = 1.0 } } },
      [ToggleIconButton.OffStyleKey] = new Style(typeof(ToggleIconButton)) { Setters = { new Setter { Property = VisualElement.OpacityProperty, Value = 0.35 } } },
    };
    var host = new ContentView { Resources = resources };
    var button = new ToggleIconButton();
    host.Content = button;

    button.Opacity.Should().Be(0.35);

    button.IsOn = true;

    button.Opacity.Should().Be(1.0);
  }
}
