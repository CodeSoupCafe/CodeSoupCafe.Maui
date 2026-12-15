using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.A2UI.Core.Surfaces;
using CodeSoupCafe.Maui.AgentUI.Catalog;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Graphics;
using Microsoft.Extensions.Logging.Abstractions;

namespace CodeSoupCafe.Maui.AgentUI.Tests;

/// <summary>Spec 018: Chip, Stepper, ProgressBar, and Loading in codesoupcafe.maui/1.0, and the basic Slider on the library SliderView.</summary>
public class CommonControlAdapterTests
{
  private const string SurfaceId = "s";
  private const string CreateSurface = """{"version": "1.0", "createSurface": {"surfaceId": "s"}}""";
  private const string LibraryCatalog = "\"@catalogId\": \"codesoupcafe.maui/1.0\"";

  [Fact]
  public async Task Chip_ShowsTextIconAndSelection()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/on", "true"));
    await host.ApplyAsync(Components($$$$"""[{"id": "root", "component": "Chip", {{{{LibraryCatalog}}}}, "text": "Work", "icon": "home", "value": {"@path": "/on"}}]"""));
    using var renderer = host.Render();

    var chip = ((ChipAdapter.ChipField)renderer.RootView!).Chip;

    chip.Text.Should().Be("Work");
    chip.IsSelected.Should().BeTrue();
    chip.IconTarget.IsVisible.Should().BeTrue();
    chip.IconSource.Should().Contain("viewBox=\"0 -960 960 960\"");
  }

  [Fact]
  public async Task ChipTap_FlipsTheBoundValue_CommitsOnce_AndRunsTheAction()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/on", "false"));
    await host.ApplyAsync(Components($$$$"""[{"id": "root", "component": "Chip", {{{{LibraryCatalog}}}}, "text": "Work", "value": {"@path": "/on"}, "action": {"event": {"name": "chipTapped"}}}]"""));
    using var renderer = host.Render();
    var commits = Commits(host.Surface);
    var chip = ((ChipAdapter.ChipField)renderer.RootView!).Chip;

    chip.Tap();
    await host.WaitForSentAsync();

    chip.IsSelected.Should().BeTrue();
    host.Surface.DataModel.Get("/on")!.GetValue<bool>().Should().BeTrue();
    commits.Should().ContainSingle().Which.Value!.GetValue<bool>().Should().BeTrue();
    host.Sent.Should().ContainSingle().Which.Action!.Name.Should().Be("chipTapped");
  }

  [Fact]
  public async Task Chip_AgentDataUpdate_ShowsInTheChip_WithNoCommit()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/on", "false"));
    await host.ApplyAsync(Components($$$$"""[{"id": "root", "component": "Chip", {{{{LibraryCatalog}}}}, "text": "Work", "value": {"@path": "/on"}}]"""));
    using var renderer = host.Render();
    var commits = Commits(host.Surface);

    await host.ApplyAsync(Model("/on", "true"));

    ((ChipAdapter.ChipField)renderer.RootView!).Chip.IsSelected.Should().BeTrue();
    commits.Should().BeEmpty();
  }

  [Fact]
  public async Task Stepper_ShowsTheRangeStepAndValue()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/count", "4"));
    await host.ApplyAsync(Components($$$$"""[{"id": "root", "component": "Stepper", {{{{LibraryCatalog}}}}, "label": "Columns", "min": 1, "max": 6, "step": 1, "value": {"@path": "/count"}}]"""));
    using var renderer = host.Render();

    var stepper = (StepperAdapter.StepperField)renderer.RootView!;

    stepper.Caption.Text.Should().Be("Columns");
    stepper.Control.Minimum.Should().Be(1);
    stepper.Control.Maximum.Should().Be(6);
    stepper.Control.Increment.Should().Be(1);
    stepper.Control.Value.Should().Be(4);
    stepper.ValueLabel.Text.Should().Be("4");
  }

  [Fact]
  public async Task Stepper_AgentDataUpdate_ShowsInTheStepper_WithNoCommit()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/count", "2"));
    await host.ApplyAsync(Components($$$$"""[{"id": "root", "component": "Stepper", {{{{LibraryCatalog}}}}, "min": 1, "max": 6, "value": {"@path": "/count"}}]"""));
    using var renderer = host.Render();
    var commits = Commits(host.Surface);

    await host.ApplyAsync(Model("/count", "5"));

    ((StepperAdapter.StepperField)renderer.RootView!).Control.Value.Should().Be(5);
    commits.Should().BeEmpty();
  }

  [Fact]
  public void StepperView_Disabled_DisablesOnlyTheStepper_AndTheRowTextKeepsItsLook()
  {
    var stepper = new StepperView { Label = "Attempts" };

    stepper.IsEnabled = false;

    stepper.Control.IsEnabled.Should().BeFalse();
    stepper.Caption.IsEnabled.Should().BeTrue();
    stepper.ValueLabel.IsEnabled.Should().BeTrue();
  }

  [Fact]
  public void ProgressBarView_HasNoColumnSpacing_UntilThePercentShows()
  {
    var bar = new ProgressBarView();
    var line = bar.Children.OfType<Grid>().Single();

    line.ColumnSpacing.Should().Be(0);
    bar.IsPercentShown = true;
    line.ColumnSpacing.Should().Be(ProgressBarView.LineSpacing);
  }

  [Fact]
  public async Task StepperTap_WritesTheValue_AndCommitsOnce()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/count", "4"));
    await host.ApplyAsync(Components($$$$"""[{"id": "root", "component": "Stepper", {{{{LibraryCatalog}}}}, "min": 1, "max": 6, "value": {"@path": "/count"}}]"""));
    using var renderer = host.Render();
    var commits = Commits(host.Surface);

    ((StepperAdapter.StepperField)renderer.RootView!).Control.Value = 5;

    host.Surface.DataModel.Get("/count")!.GetValue<double>().Should().Be(5);
    commits.Should().ContainSingle().Which.Value!.GetValue<double>().Should().Be(5);
  }

  [Fact]
  public async Task ReadOnly_ChipAndStepper_TakeNoInput_AndCommitNothing()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/", """{"on": false, "count": 4}"""));
    await host.ApplyAsync(Components($$$$"""
      [{"id": "root", "component": "Column", "children": ["chip", "count"]},
       {"id": "chip", "component": "Chip", {{{{LibraryCatalog}}}}, "text": "Work", "value": {"@path": "/on"}},
       {"id": "count", "component": "Stepper", {{{{LibraryCatalog}}}}, "min": 1, "max": 6, "value": {"@path": "/count"}}]
      """));
    using var renderer = host.Render();
    var commits = Commits(host.Surface);
    var chip = (ChipAdapter.ChipField)renderer.RenderedViews["chip"];
    var stepper = (StepperAdapter.StepperField)renderer.RenderedViews["count"];

    host.Surface.IsReadOnly = true;
    stepper.Control.Value = 5;

    commits.Should().BeEmpty();
    host.Surface.DataModel.Get("/count")!.GetValue<double>().Should().Be(4);
    stepper.Control.Value.Should().Be(4);
    new View[] { chip, stepper }.Should().OnlyContain(view => view.InputTransparent);
  }

  [Fact]
  public async Task ProgressBar_ShowsTheClampedValueAndPercent()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/done", "0.25"));
    await host.ApplyAsync(Components($$$$"""[{"id": "root", "component": "ProgressBar", {{{{LibraryCatalog}}}}, "label": "Download", "value": {"@path": "/done"}}]"""));
    using var renderer = host.Render();
    var bar = (ProgressBarView)renderer.RootView!;

    bar.Caption.Text.Should().Be("Download");
    bar.Control.Progress.Should().Be(0.25);
    bar.PercentLabel.IsVisible.Should().BeTrue();

    await host.ApplyAsync(Model("/done", "1.7"));

    bar.Control.Progress.Should().Be(1);
  }

  [Fact]
  public async Task Loading_RunsWhileActive_AndStopsWhenTheDataTurnsItOff()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/busy", "true"));
    await host.ApplyAsync(Components($$$$"""[{"id": "root", "component": "Loading", {{{{LibraryCatalog}}}}, "text": "Thinking", "active": {"@path": "/busy"}}]"""));
    using var renderer = host.Render();
    var loading = (LoadingOverlay)renderer.RootView!;

    loading.Message.Should().Be("Thinking");
    loading.Spinner.IsRunning.Should().BeTrue();
    loading.IsCovering.Should().BeFalse();

    await host.ApplyAsync(Model("/busy", "false"));

    loading.Spinner.IsRunning.Should().BeFalse();
    loading.IsLoading.Should().BeFalse();
  }

  [Fact]
  public async Task Loading_WithNoActive_Runs()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components($$$$"""[{"id": "root", "component": "Loading", {{{{LibraryCatalog}}}}}]"""));
    using var renderer = host.Render();

    ((LoadingOverlay)renderer.RootView!).IsLoading.Should().BeTrue();
  }

  [Fact]
  public async Task BasicSlider_OnTheLibrarySliderView_SnapsAndIsTwoWay()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/level", "2"));
    await host.ApplyAsync(Components("""[{"id": "root", "component": "Slider", "label": "Level", "min": 0, "max": 10, "steps": 5, "value": {"@path": "/level"}}]"""));
    using var renderer = host.Render();
    var slider = (SliderAdapter.SliderField)renderer.RootView!;

    slider.Should().BeAssignableTo<SliderView>();
    slider.Caption.Text.Should().Be("Level");
    slider.Control.Value.Should().Be(2);

    slider.Control.Value = 3.1;

    slider.Control.Value.Should().Be(4);
    host.Surface.DataModel.Get("/level")!.GetValue<double>().Should().Be(4);

    await host.ApplyAsync(Model("/level", "6"));

    slider.Control.Value.Should().Be(6);
  }

  [Fact]
  public void SliderView_Alone_SnapsToSteps_AndKeepsValueInRange()
  {
    var slider = new SliderView { Minimum = 0, Maximum = 10, Steps = 5 };
    var changes = new List<double>();
    slider.ValueChanged += (_, e) => changes.Add(e.NewValue);

    slider.Value = 3.1;
    slider.Value = 42;
    slider.Value = 42;

    slider.Value.Should().Be(10);
    slider.Control.Value.Should().Be(10);
    changes.Should().Equal(4, 10);
  }

  [Fact]
  public void SliderView_Colors_ReachTheInnerSlider_AndTheDisabledColorCoversAll()
  {
    var slider = new SliderView { ThumbColor = Colors.Blue, TrackColor = Colors.Green, MaximumTrackColor = Colors.Silver, DisabledColor = Colors.Gray };

    slider.Control.ThumbColor.Should().Be(Colors.Blue);
    slider.Control.MinimumTrackColor.Should().Be(Colors.Green);
    slider.Control.MaximumTrackColor.Should().Be(Colors.Silver);

    slider.IsEnabled = false;

    slider.Control.ThumbColor.Should().Be(Colors.Gray);
    slider.Control.MinimumTrackColor.Should().Be(Colors.Gray);
    slider.Control.MaximumTrackColor.Should().Be(Colors.Gray);

    slider.IsEnabled = true;

    slider.Control.ThumbColor.Should().Be(Colors.Blue);
    slider.Control.MaximumTrackColor.Should().Be(Colors.Silver);
  }

  [Fact]
  public void SliderView_InADisabledParent_ShowsTheDisabledColor()
  {
    var slider = new SliderView { ThumbColor = Colors.Blue, DisabledColor = Colors.Gray };
    var parent = new VerticalStackLayout { Children = { slider } };

    parent.IsEnabled = false;

    slider.Control.ThumbColor.Should().Be(Colors.Gray);
    slider.Control.MinimumTrackColor.Should().Be(Colors.Gray);
  }

  [Fact]
  public void SliderView_UnderADisabledGrandparent_AndAddedToADisabledParent_ShowsTheDisabledColor()
  {
    var nested = new SliderView { ThumbColor = Colors.Blue, DisabledColor = Colors.Gray };
    var grandparent = new VerticalStackLayout { Children = { new VerticalStackLayout { Children = { nested } } } };
    var late = new SliderView { ThumbColor = Colors.Blue, DisabledColor = Colors.Gray };
    var disabledParent = new VerticalStackLayout { IsEnabled = false };

    grandparent.IsEnabled = false;
    disabledParent.Children.Add(late);

    nested.Control.ThumbColor.Should().Be(Colors.Gray);
    late.Control.ThumbColor.Should().Be(Colors.Gray);
  }

  [Fact]
  public void SliderView_BoundValueOutOfRange_IsNotWrittenBack_AsWithTheStockSlider()
  {
    CodeSoupCafe.Maui.Tests.InlineDispatcher.Install();
    var stockModel = new SliderModel { Position = 120 };
    var libraryModel = new SliderModel { Position = 120 };
    var stock = new Slider { BindingContext = stockModel };
    var library = new SliderView { BindingContext = libraryModel };

    stock.SetBinding(Slider.ValueProperty, nameof(SliderModel.Position));
    stock.SetBinding(Slider.MaximumProperty, nameof(SliderModel.Duration));
    library.SetBinding(SliderView.ValueProperty, nameof(SliderModel.Position));
    library.SetBinding(SliderView.MaximumProperty, nameof(SliderModel.Duration));
    stockModel.Duration = 300;
    libraryModel.Duration = 300;

    libraryModel.Position.Should().Be(stockModel.Position);
    library.Value.Should().Be(stock.Value);
  }

  [Fact]
  public void SliderView_RangeShrink_WritesTheFittedValueBack_AsWithTheStockSlider()
  {
    CodeSoupCafe.Maui.Tests.InlineDispatcher.Install();
    var stockModel = new SliderModel { Position = 5, Duration = 10 };
    var libraryModel = new SliderModel { Position = 5, Duration = 10 };
    var stock = new Slider { BindingContext = stockModel };
    var library = new SliderView { BindingContext = libraryModel };
    stock.SetBinding(Slider.MaximumProperty, nameof(SliderModel.Duration));
    stock.SetBinding(Slider.ValueProperty, nameof(SliderModel.Position));
    library.SetBinding(SliderView.MaximumProperty, nameof(SliderModel.Duration));
    library.SetBinding(SliderView.ValueProperty, nameof(SliderModel.Position));

    stockModel.Duration = 3;
    libraryModel.Duration = 3;

    stockModel.Position.Should().Be(3);
    libraryModel.Position.Should().Be(3);
    library.Control.Value.Should().Be(3);
  }

  [Fact]
  public void SliderView_UnsetColors_LeaveTheInnerSliderUnset()
  {
    var slider = new SliderView { DisabledColor = Colors.Gray };

    slider.IsEnabled = false;
    slider.IsEnabled = true;

    slider.Control.IsSet(Slider.ThumbColorProperty).Should().BeFalse();
    slider.Control.IsSet(Slider.MaximumTrackColorProperty).Should().BeFalse();
  }

  [Fact]
  public void SliderView_Description_IsOnTheInnerSliderOnly()
  {
    var slider = new SliderView { Description = "Brightness" };

    SemanticProperties.GetDescription(slider.Control).Should().Be("Brightness");
    slider.IsSet(SemanticProperties.DescriptionProperty).Should().BeFalse();
  }

  private sealed class SliderModel : System.ComponentModel.INotifyPropertyChanged
  {
    private double position;
    private double duration = 1;

    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public double Position
    {
      get => position;
      set => Set(ref position, value, nameof(Position));
    }

    public double Duration
    {
      get => duration;
      set => Set(ref duration, value, nameof(Duration));
    }

    private void Set(ref double field, double value, string name)
    {
      if (field != value)
      {
        field = value;
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
      }
    }
  }

  [Fact]
  public void StepperView_Alone_FormatsTheValue_AndClampsIt()
  {
    var stepper = new StepperView { Minimum = 1, Maximum = 3, ValueFormat = "{0} items" };

    stepper.Value = 3;
    stepper.Value = 9;

    stepper.Value.Should().Be(3);
    stepper.Control.Value.Should().Be(3);
    stepper.ValueLabel.Text.Should().Be("3 items");
  }

  [Fact]
  public void StepperView_BoundValueOutOfRange_IsNotWrittenBack_AsWithTheStockStepper()
  {
    CodeSoupCafe.Maui.Tests.InlineDispatcher.Install();
    var stockModel = new SliderModel { Position = 120 };
    var libraryModel = new SliderModel { Position = 120 };
    var stock = new Stepper { BindingContext = stockModel };
    var library = new StepperView { BindingContext = libraryModel };

    stock.SetBinding(Stepper.ValueProperty, nameof(SliderModel.Position));
    stock.SetBinding(Stepper.MaximumProperty, nameof(SliderModel.Duration));
    library.SetBinding(StepperView.ValueProperty, nameof(SliderModel.Position));
    library.SetBinding(StepperView.MaximumProperty, nameof(SliderModel.Duration));
    stockModel.Duration = 300;
    libraryModel.Duration = 300;

    libraryModel.Position.Should().Be(stockModel.Position);
    library.Value.Should().Be(stock.Value);
  }

  [Fact]
  public void StepperView_RangeShrink_WritesTheFittedValueBack_AsWithTheStockStepper()
  {
    CodeSoupCafe.Maui.Tests.InlineDispatcher.Install();
    var stockModel = new SliderModel { Position = 5, Duration = 10 };
    var libraryModel = new SliderModel { Position = 5, Duration = 10 };
    var stock = new Stepper { BindingContext = stockModel };
    var library = new StepperView { BindingContext = libraryModel };
    stock.SetBinding(Stepper.MaximumProperty, nameof(SliderModel.Duration));
    stock.SetBinding(Stepper.ValueProperty, nameof(SliderModel.Position));
    library.SetBinding(StepperView.MaximumProperty, nameof(SliderModel.Duration));
    library.SetBinding(StepperView.ValueProperty, nameof(SliderModel.Position));

    stockModel.Duration = 3;
    libraryModel.Duration = 3;

    stockModel.Position.Should().Be(3);
    libraryModel.Position.Should().Be(3);
    library.Control.Value.Should().Be(3);
  }

  [Fact]
  public void StepperView_WithNoLabel_TheValueTextTakesTheCaptionPlace_AndDescribesTheStepper()
  {
    var stepper = new StepperView { Minimum = 1, Maximum = 10, ValueFormat = "Iterations: {0}", Value = 3 };

    stepper.Caption.IsVisible.Should().BeFalse();
    Grid.GetColumn(stepper.ValueLabel).Should().Be(0);
    Grid.GetColumnSpan(stepper.ValueLabel).Should().Be(2);
    stepper.ValueLabel.Text.Should().Be("Iterations: 3");
    SemanticProperties.GetDescription(stepper.Control).Should().Be("Iterations: 3");

    stepper.Label = "Columns";

    Grid.GetColumn(stepper.ValueLabel).Should().Be(1);
    Grid.GetColumnSpan(stepper.ValueLabel).Should().Be(1);
    SemanticProperties.GetDescription(stepper.Control).Should().Be("Columns");
  }

  [Fact]
  public void StepperView_TextProperties_ReachBothLabels_AndUnsetOnesStayClear()
  {
    var stepper = new StepperView { FontSize = 13, FontAttributes = FontAttributes.Bold };

    stepper.ValueLabel.FontSize.Should().Be(13);
    stepper.Caption.FontAttributes.Should().Be(FontAttributes.Bold);
    stepper.ValueLabel.IsSet(Label.TextColorProperty).Should().BeFalse();

    stepper.TextColor = Colors.Red;

    stepper.Caption.TextColor.Should().Be(Colors.Red);
    stepper.ValueLabel.TextColor.Should().Be(Colors.Red);
  }

  [Fact]
  public void ProgressBarView_BarHeight_SetsTheInnerBar_AndANullColorClearsIt()
  {
    var bar = new ProgressBarView { BarHeight = 4, ProgressColor = Colors.Blue };

    bar.Control.HeightRequest.Should().Be(4);
    bar.Control.ProgressColor.Should().Be(Colors.Blue);

    bar.ProgressColor = null;

    bar.Control.IsSet(ProgressBar.ProgressColorProperty).Should().BeFalse();
  }

  [Fact]
  public void LoadingOverlay_Inline_ShowsOnlyWhileLoading_AndACoveringOneStaysVisible()
  {
    var inline = new LoadingOverlay { IsLoading = false };
    var covering = new LoadingOverlay { Body = new Label(), IsLoading = false };

    inline.IsVisible.Should().BeFalse();
    covering.IsVisible.Should().BeTrue();

    inline.IsLoading = true;

    inline.IsVisible.Should().BeTrue();
  }

  [Fact]
  public void LoadingOverlay_SpinnerSize_OverridesThePlacementSize_AndNullColorsClear()
  {
    var platform = new LoadingOverlay { SpinnerSize = -1 };
    var fixedSize = new LoadingOverlay { Body = new Label(), SpinnerSize = 14 };
    var plain = new LoadingOverlay { SpinnerColor = Colors.Red };

    platform.Spinner.WidthRequest.Should().Be(-1);
    fixedSize.Spinner.HeightRequest.Should().Be(14);
    plain.Spinner.WidthRequest.Should().Be(LoadingOverlay.DefaultSpinnerSize);

    plain.SpinnerColor = null;
    plain.MessageColor = null;

    plain.Spinner.IsSet(ActivityIndicator.ColorProperty).Should().BeFalse();
    plain.MessageLabel.IsSet(Label.TextColorProperty).Should().BeFalse();
  }

  [Fact]
  public void ChipView_Tap_RaisesTappedAndRunsTheCommand_WithoutChangingSelection()
  {
    var runs = 0;
    var chip = new ChipView { Text = "A", Command = new Command(() => runs++) };
    var tapped = false;
    chip.Tapped += (_, _) => tapped = true;

    chip.Tap();

    tapped.Should().BeTrue();
    runs.Should().Be(1);
    chip.IsSelected.Should().BeFalse();
  }

  [Fact]
  public void ChipView_SelectedStrokeThickness_AppliesOnlyWhileSelected_AndKeepsTheNormalValue()
  {
    var chip = new ChipView { StrokeThickness = 1.5, SelectedStrokeThickness = 2 };

    chip.StrokeThickness.Should().Be(1.5);
    chip.IsSelected = true;
    chip.StrokeThickness.Should().Be(2);
    chip.IsSelected = false;
    chip.StrokeThickness.Should().Be(1.5);
  }

  [Fact]
  public void ChipView_WithoutSelectedStrokeThickness_KeepsStrokeThicknessWhenSelected()
  {
    var chip = new ChipView { StrokeThickness = 1.5, IsSelected = true };

    chip.StrokeThickness.Should().Be(1.5);
  }

  [Fact]
  public void ChipView_IconCommand_RunsOnlyTheIconCommand_AndMakesTheIconATapTarget()
  {
    var chipRuns = 0;
    var iconRuns = 0;
    var chip = new ChipView
    {
      Text = "Work",
      IconSource = CscIcons.Close,
      Command = new Command(() => chipRuns++),
      IconCommand = new Command(() => iconRuns++),
      IconDescription = "Remove",
    };

    chip.TapIcon();

    iconRuns.Should().Be(1);
    chipRuns.Should().Be(0);
    chip.IconTarget.GestureRecognizers.Should().ContainSingle();
    chip.IconTarget.Padding.Should().Be(ChipView.IconTargetPadding);
    SemanticProperties.GetDescription(chip.IconTarget).Should().Be("Remove");
    chip.Label.InputTransparent.Should().BeTrue();
  }

  [Fact]
  public void ChipView_WithoutIconCommand_TheIconTakesNoTouch()
  {
    var chip = new ChipView { Text = "Work", IconSource = CscIcons.Close };

    chip.IconTarget.GestureRecognizers.Should().BeEmpty();
    chip.Content.Should().BeOfType<Grid>().Which.InputTransparent.Should().BeTrue();
  }

  [Fact]
  public void ChipView_TakesATap_OnlyWithACommandOrATappedHandler()
  {
    var badge = new ChipView { Text = "Health" };
    var withCommand = new ChipView { Text = "Work", Command = new Command(() => { }) };
    var withHandler = new ChipView { Text = "Home" };
    EventHandler handler = (_, _) => { };
    withHandler.Tapped += handler;

    badge.IsTapTarget.Should().BeFalse();
    withCommand.IsTapTarget.Should().BeTrue();
    withHandler.IsTapTarget.Should().BeTrue();
    withHandler.Tapped -= handler;
    withHandler.IsTapTarget.Should().BeFalse();
  }

  [Fact]
  public void ChipView_DescriptionSetByTheOwner_IsKept_AndOtherwiseFollowsTheText()
  {
    var owned = new ChipView();
    SemanticProperties.SetDescription(owned, "Work, 3 tasks");
    owned.Text = "Work";
    var plain = new ChipView { Text = "Home" };
    plain.Text = "Garden";

    SemanticProperties.GetDescription(owned).Should().Be("Work, 3 tasks");
    SemanticProperties.GetDescription(plain).Should().Be("Garden");
  }

  [Fact]
  public void ChipView_IconAfterText_PutsTheIconLast_WithTheSetSpacing()
  {
    var chip = new ChipView { Text = "Today 9:00", IconSource = CscIcons.Close, IsIconAfterText = true, IconSpacing = 4 };
    var row = chip.Content.Should().BeOfType<Grid>().Subject;

    Grid.GetColumn(chip.Label).Should().Be(0);
    Grid.GetColumn(chip.IconTarget).Should().Be(1);
    row.ColumnSpacing.Should().Be(4);
  }

  [Fact]
  public void ChipView_WithoutAnIcon_HasNoGapBeforeTheText_AndTheTextCanWrap()
  {
    var chip = new ChipView { Text = "A long trust status" };
    var row = chip.Content.Should().BeOfType<Grid>().Subject;

    row.ColumnSpacing.Should().Be(0);
    chip.Label.LineBreakMode.Should().Be(LineBreakMode.WordWrap);
  }

  [Fact]
  public void ChipView_StrokeThicknessFromAStyle_SurvivesSelectionToggles()
  {
    var style = new Style(typeof(ChipView));
    style.Setters.Add(new Setter { Property = Border.StrokeThicknessProperty, Value = 1.5 });
    style.Setters.Add(new Setter { Property = ChipView.FillColorProperty, Value = Colors.White });
    style.Setters.Add(new Setter { Property = ChipView.SelectedStrokeThicknessProperty, Value = 2d });
    var chip = new ChipView { Style = style };

    chip.StrokeThickness.Should().Be(1.5);
    chip.IsSelected = true;
    chip.StrokeThickness.Should().Be(2);
    chip.IsSelected = false;
    chip.StrokeThickness.Should().Be(1.5);
  }

  [Fact]
  public void ChipView_DescriptionBoundAfterTheText_IsKept_AndLaterTextDoesNotReplaceIt()
  {
    var chip = new ChipView { Text = "Work" };
    chip.SetBinding(SemanticProperties.DescriptionProperty, new Binding(nameof(Label.Text), source: new Label { Text = "Work, 3 tasks" }));
    chip.Text = "Home";

    SemanticProperties.GetDescription(chip).Should().Be("Work, 3 tasks");
  }

  [Fact]
  public void ChipView_IconColor_TintsTheIcon_AndTheTextKeepsItsColor()
  {
    var chip = new ChipView { TextColor = Colors.Black, IconColor = Colors.Red };

    chip.Icon.TintColor.Should().Be(Colors.Red);
    chip.Label.TextColor.Should().Be(Colors.Black);
  }

  [Fact]
  public void LoadingOverlay_WithABody_CoversIt_AndTheInlineForm_DoesNot()
  {
    var inline = new LoadingOverlay { Message = "Loading" };
    var covering = new LoadingOverlay { Body = new Label { Text = "Body" }, IsLoading = false };

    inline.IsCovering.Should().BeFalse();
    inline.Spinner.IsRunning.Should().BeTrue();
    covering.IsCovering.Should().BeTrue();
    covering.Children.First().Should().BeOfType<Label>();
    covering.Spinner.IsRunning.Should().BeFalse();
  }

  private static string Components(string componentsJson) =>
    $$$"""{"version": "1.0", "updateComponents": {"surfaceId": "s", "components": {{{componentsJson}}}}}""";

  private static string Model(string path, string valueJson) =>
    $$$"""{"version": "1.0", "updateDataModel": {"surfaceId": "s", "path": "{{{path}}}", "value": {{{valueJson}}}}}""";

  private static List<ValueCommittedEventArgs> Commits(Surface surface)
  {
    var commits = new List<ValueCommittedEventArgs>();
    surface.ValueCommitted += (_, e) => commits.Add(e);
    return commits;
  }

  private const string Places = """[{"name": "Harbor Bistro", "area": "Pier 4", "link": "https://harbor.example"}, {"name": "Noodle Bar", "area": "Old Town", "link": "https://noodle.example"}]""";

  private static string CardStrip(string action = "") =>
    $$$$"""[{"id": "root", "component": "CardStrip", {{{{LibraryCatalog}}}}, "items": {"@path": "/places"}, "title": {"@path": "name"}, "caption": {"@path": "area"}{{{{action}}}}}]""";

  [Fact]
  public async Task CardStrip_ShowsOneCardForEachEntry_WithItsOwnTitleAndCaption()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/places", Places));
    await host.ApplyAsync(Components(CardStrip()));
    using var renderer = host.Render();

    var strip = (CardStripAdapter.CardStripView)renderer.RootView!;

    strip.Orientation.Should().Be(ScrollOrientation.Horizontal);
    strip.ShownCards.Should().Equal(new CardStripAdapter.CardStripCard("Harbor Bistro", "Pier 4"), new CardStripAdapter.CardStripCard("Noodle Bar", "Old Town"));
    var cards = ((HorizontalStackLayout)strip.Content).Children.Cast<Border>().ToArray();
    cards.Should().HaveCount(2).And.OnlyContain(card => card.WidthRequest == LibraryTheme.CardStripCardWidth);
    SemanticProperties.GetDescription(cards[0]).Should().Be("Harbor Bistro");
    SemanticProperties.GetHint(cards[0]).Should().Be("Pier 4");
  }

  [Fact]
  public async Task CardStripTap_RunsTheActionForTheTappedEntry()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/places", Places));
    await host.ApplyAsync(Components(CardStrip(""", "action": {"event": {"name": "placeTapped", "context": {"link": {"@path": "link"}}}}""")));
    using var renderer = host.Render();
    var strip = (CardStripAdapter.CardStripView)renderer.RootView!;

    strip.Tap(1);
    await host.WaitForSentAsync();

    var action = host.Sent.Should().ContainSingle().Which.Action!;
    action.Name.Should().Be("placeTapped");
    action.Context["link"]!.GetValue<string>().Should().Be("https://noodle.example");
  }

  [Fact]
  public async Task CardStrip_NewEntry_AddsItsCard()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/places", Places));
    await host.ApplyAsync(Components(CardStrip()));
    using var renderer = host.Render();
    var strip = (CardStripAdapter.CardStripView)renderer.RootView!;

    await host.ApplyAsync(Model("/places/2", """{"name": "Tea House", "area": "Hill", "link": "https://tea.example"}"""));

    strip.ShownCards.Select(card => card.Title).Should().Equal("Harbor Bistro", "Noodle Bar", "Tea House");
  }

  [Fact]
  public async Task CardStripTap_OnAReadOnlySurface_RunsAViewingFunctionForTheTappedEntry()
  {
    var called = new TaskCompletionSource<JsonObject>(TaskCreationOptions.RunContinuationsAsynchronously);
    await using var host = Host.Create(functions => functions.Register("app/1.0", new RecordingFunction("showPlace", called), isViewing: true));
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/places", Places));
    await host.ApplyAsync(Components(CardStrip(""", "action": {"functionCall": {"@call": "showPlace", "catalogId": "app/1.0", "args": {"link": {"@path": "link"}}}}""")));
    using var renderer = host.Render();
    var strip = (CardStripAdapter.CardStripView)renderer.RootView!;
    host.Surface.IsReadOnly = true;

    strip.Tap(1);

    var arguments = await called.Task.WaitAsync(TimeSpan.FromSeconds(5));
    arguments["link"]!.GetValue<string>().Should().Be("https://noodle.example");
  }

  /// <summary>An app function that records the arguments of its call.</summary>
  private sealed class RecordingFunction(string name, TaskCompletionSource<JsonObject> called) : IRendererFunction
  {
    public string Name => name;

    public FunctionCallers AllowedCallers => FunctionCallers.Renderer;

    public bool RequiresUserActivation => true;

    public JsonObject Definition => new();

    public JsonNode? Invoke(FunctionInvocation invocation)
    {
      called.TrySetResult(invocation.Arguments);
      return JsonValue.Create(true);
    }
  }

  [Fact]
  public async Task CardStripTap_OnAReadOnlySurface_SendsNoEvent()
  {
    await using var host = Host.Create();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/places", Places));
    await host.ApplyAsync(Components(CardStrip(""", "action": {"event": {"name": "placeTapped"}}""")));
    using var renderer = host.Render();
    var strip = (CardStripAdapter.CardStripView)renderer.RootView!;
    host.Surface.IsReadOnly = true;

    strip.Tap(0);

    host.Sent.Should().BeEmpty();
  }

  private sealed class Host : IAsyncDisposable
  {
    private readonly SemaphoreSlim sentSignal = new(0);

    private Host(Action<FunctionRegistry>? configureFunctions)
    {
      var functions = FunctionRegistry.CreateBasic();
      configureFunctions?.Invoke(functions);
      var registry = new ComponentAdapterRegistry().AddBasicCatalog().UseCodeSoupCafeCatalog(functions);
      Processor = new A2UIProcessor(functions);
      Session = new A2UISession(Processor, registry);
      Session.MessageSent += (_, message) =>
      {
        lock (Sent)
        {
          Sent.Add(message);
        }

        sentSignal.Release();
      };
    }

    public A2UIProcessor Processor { get; }

    public A2UISession Session { get; }

    public List<RendererToAgentEnvelope> Sent { get; } = [];

    public Surface Surface => Processor.Surfaces.TryGet(SurfaceId, out var surface) ? surface : throw new InvalidOperationException("No surface yet.");

    public static Host Create(Action<FunctionRegistry>? configureFunctions = null) => new(configureFunctions);

    public Task ApplyAsync(string json) => Session.ApplyAsync(AgentToRendererEnvelope.Parse(json));

    // An action goes to the agent on a task, so the test waits for the send, not for a time.
    public Task WaitForSentAsync() => sentSignal.WaitAsync();

    // No dispatcher: each change flushes at once on the thread that made it.
    public SurfaceRenderer Render() => new(Session, Surface, null, NullLogger.Instance);

    public ValueTask DisposeAsync() => Session.DisposeAsync();
  }
}
