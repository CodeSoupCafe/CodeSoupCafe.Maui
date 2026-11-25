namespace AgentUI.Sample.Library;

using System.Globalization;
using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.Controls;

/// <summary>ChipView in each look, SliderView, StepperView, ProgressBarView, and LoadingOverlay inline and over a body (spec 018).</summary>
public sealed class CommonControlsPage : ShowcasePage
{
  private const char NameSeparator = ';';
  private const double ProgressStep = 0.25;
  private const double SteppedMaximum = 10;
  private const double SteppedSteps = 5;
  private const double ColumnsMinimum = 1;
  private const double ColumnsMaximum = 6;
  private const string StarIconName = "star";

  public CommonControlsPage()
    : base(SampleStrings.CommonControlsPageTitle)
  {
    SetSections(
      Section(SampleStrings.ChipTitle, SampleStrings.ChipDescription, Chips()),
      Section(SampleStrings.SliderTitle, SampleStrings.SliderDescription, Sliders()),
      Section(SampleStrings.StepperTitle, SampleStrings.StepperDescription, Steppers()),
      Section(SampleStrings.ProgressBarTitle, SampleStrings.ProgressBarDescription, Progress()),
      Section(SampleStrings.LoadingTitle, SampleStrings.LoadingDescription, Loading()));
  }

  private static string[] Names(string list) => list.Split(NameSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

  // Filter chips: one on at a time. Option chips: any number on. The compact and icon chips show the two other looks.
  private static View Chips()
  {
    var selected = new Label();
    var filters = Names(SampleStrings.FilterChipNames).Select(name => new ChipView { Text = name }).ToList();
    var options = Names(SampleStrings.OptionChipNames).Select(name => new ChipView { Text = name }).ToList();
    void ShowSelected()
    {
      var on = filters.Concat(options).Where(chip => chip.IsSelected).Select(chip => chip.Text).ToList();
      selected.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.SelectedChipsFormat, on.Count == 0 ? SampleStrings.NoneText : string.Join(", ", on));
    }

    foreach (var chip in filters)
    {
      chip.Tapped += (sender, _) =>
      {
        foreach (var other in filters)
        {
          other.IsSelected = other == sender;
        }

        ShowSelected();
      };
    }

    foreach (var chip in options)
    {
      chip.Tapped += (_, _) =>
      {
        chip.IsSelected = !chip.IsSelected;
        ShowSelected();
      };
    }

    filters[0].IsSelected = true;
    ShowSelected();

    var compact = new ChipView { Text = SampleStrings.CompactChipText };
    compact.SetDynamicResource(StyleProperty, ChipView.CompactStyleKey);
    var starred = new ChipView { Text = SampleStrings.IconChipText, IconSource = IconSvg.FromMaterialName(StarIconName), IsSelected = true };
    starred.Tapped += (_, _) => starred.IsSelected = !starred.IsSelected;

    var stack = new VerticalStackLayout { Spacing = 4 };
    stack.Add(Wrap([.. filters]));
    stack.Add(Wrap([.. options]));
    stack.Add(Wrap(compact, starred));
    stack.Add(selected);
    return stack;
  }

  private static View Sliders()
  {
    var unitValue = new Label();
    var unit = new SliderView { Label = SampleStrings.UnitSliderLabel, Value = 0.5 };
    unit.ValueChanged += (_, e) => unitValue.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.SliderValueFormat, e.NewValue);
    unitValue.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.SliderValueFormat, unit.Value);

    var steppedValue = new Label();
    var stepped = new SliderView { Label = SampleStrings.SteppedSliderLabel, Maximum = SteppedMaximum, Steps = SteppedSteps, Value = 4 };
    stepped.ValueChanged += (_, e) => steppedValue.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.SliderValueFormat, e.NewValue);
    steppedValue.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.SliderValueFormat, stepped.Value);

    var stack = new VerticalStackLayout { Spacing = 8 };
    stack.Add(unit);
    stack.Add(unitValue);
    stack.Add(stepped);
    stack.Add(steppedValue);
    return stack;
  }

  private static View Steppers()
  {
    var stack = new VerticalStackLayout { Spacing = 8 };
    stack.Add(new StepperView { Label = SampleStrings.ColumnsLabel, Minimum = ColumnsMinimum, Maximum = ColumnsMaximum, Value = 3 });
    stack.Add(new StepperView { Label = SampleStrings.ColumnsLabel, Minimum = ColumnsMinimum, Maximum = ColumnsMaximum, Value = 2, ValueFormat = SampleStrings.ColumnsValueFormat });
    return stack;
  }

  private static View Progress()
  {
    var bar = new ProgressBarView { Label = SampleStrings.DownloadLabel, Progress = ProgressStep, IsPercentShown = true };
    var plain = new ProgressBarView { Progress = 0.6 };
    var stack = new VerticalStackLayout { Spacing = 8 };
    stack.Add(bar);
    stack.Add(plain);
    stack.Add(Wrap(
      Action(SampleStrings.AdvanceButton, () => bar.Progress = bar.Progress >= 1 ? 0 : bar.Progress + ProgressStep),
      Action(SampleStrings.ResetButton, () => bar.Progress = 0)));
    return stack;
  }

  private static View Loading()
  {
    var inline = new LoadingOverlay { Message = SampleStrings.LoadingMessage };
    var body = new Label { Text = SampleStrings.LoadingBodyText, Padding = 24 };
    var covering = new LoadingOverlay { Body = body, Message = SampleStrings.LoadingMessage };
    var stack = new VerticalStackLayout { Spacing = 8 };
    stack.Add(inline);
    stack.Add(covering);
    stack.Add(Wrap(Action(SampleStrings.ToggleLoadingButton, () =>
    {
      inline.IsLoading = !inline.IsLoading;
      covering.IsLoading = !covering.IsLoading;
    })));
    return stack;
  }
}
