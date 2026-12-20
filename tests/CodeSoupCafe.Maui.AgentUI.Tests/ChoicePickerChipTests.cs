using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.Controls;

namespace CodeSoupCafe.Maui.AgentUI.Tests;

/// <summary>The chips of a ChoicePicker in the real MAUI flex layout. Only the text measure is a stub.</summary>
public class ChoicePickerChipTests
{
  private const double LineHeight = 34;

  private static readonly string[] IssueLabels =
    ["Used the wrong tool", "Did nothing", "Wrong details", "Wrong or incomplete answer", "Said it can't do this", "Something else"];

  [Fact]
  public void Chips_KeepTheWidthOfTheirText_AtEachRowWidth()
  {
    var squeezed = new List<string>();
    for (var rowWidth = 220; rowWidth <= 900; rowWidth++)
    {
      var chips = LayOut(PickerOf(IssueLabels), rowWidth, out _);
      squeezed.AddRange(chips.Where(chip => chip.Frame.Width < TextMeasureHandler.Of(chip).Measured.Width - 0.01).Select(chip => $"{rowWidth}: {chip.Frame.Width}"));
    }

    squeezed.Should().BeEmpty();
  }

  [Fact]
  public void Chips_KeepTheHeightOfTheirText_InsideTheMeasuredHeight()
  {
    var chips = LayOut(PickerOf(IssueLabels), rowWidth: 379, out var height);

    chips.Should().OnlyContain(chip => Math.Abs(chip.Frame.Height - LineHeight) < 0.01);
    chips.Should().OnlyContain(chip => chip.Frame.Top >= 0 && chip.Frame.Bottom <= height);
  }

  [Fact]
  public void Chip_WithTextLongerThanTheRow_StaysInTheRow_AndShowsEachLine()
  {
    var chip = LayOut(PickerOf([new string('a', 80)]), rowWidth: 300, out var height).Single();

    chip.Frame.Right.Should().BeLessThanOrEqualTo(300);
    chip.Frame.Height.Should().BeApproximately(LineHeight * 3, 0.01);
    chip.Frame.Bottom.Should().BeLessThanOrEqualTo(height);
  }

  [Fact]
  public void Chip_Tap_PicksOneOption_AndASecondTapKeepsIt()
  {
    var picker = PickerOf(IssueLabels);
    var raised = new List<IReadOnlyList<string>>();
    picker.SelectionChanged += (_, selected) => raised.Add(selected);
    var chips = ChipsOf(picker).Cast<ChipView>().ToList();

    chips[0].Tap();
    chips[1].Tap();
    chips[1].Tap();

    picker.Selected.Should().Equal(IssueLabels[1]);
    chips.Where(chip => chip.IsSelected).Should().Equal(chips[1]);
    raised.Should().HaveCount(2);
  }

  [Fact]
  public void Chip_Tap_TakesAPickBack_WhenMoreThanOneCanBePicked()
  {
    var picker = PickerOf(IssueLabels, multiple: true);
    var chips = ChipsOf(picker).Cast<ChipView>().ToList();

    chips[0].Tap();
    chips[1].Tap();
    chips[0].Tap();

    picker.Selected.Should().Equal(IssueLabels[1]);
    chips.Where(chip => chip.IsSelected).Should().Equal(chips[1]);
  }

  private static ChoicePickerAdapter.ChoicePickerView PickerOf(IEnumerable<string> labels, bool multiple = false)
  {
    var picker = new ChoicePickerAdapter.ChoicePickerView();
    picker.Show([.. labels.Select(label => new ChoicePickerAdapter.ChoiceOption(label, label))], multiple, chips: true, filterable: false, []);
    return picker;
  }

  private static FlexLayout RowOf(ChoicePickerAdapter.ChoicePickerView picker) => picker.Children.OfType<FlexLayout>().Single();

  private static List<Border> ChipsOf(ChoicePickerAdapter.ChoicePickerView picker) => [.. RowOf(picker).Children.Cast<Border>()];

  // The same two passes as on a device: a measure with a free height, then an arrange in the measured size.
  private static List<Border> LayOut(ChoicePickerAdapter.ChoicePickerView picker, double rowWidth, out double height)
  {
    var chips = ChipsOf(picker);
    var labels = chips.Select(chip => chip.GetVisualTreeDescendants().OfType<Label>().Single().Text).ToList();
    for (var index = 0; index < chips.Count; index++)
    {
      chips[index].Handler = new TextMeasureHandler(labels[index]);
    }

    var row = RowOf(picker);
    height = row.CrossPlatformMeasure(rowWidth, double.PositiveInfinity).Height;
    row.CrossPlatformArrange(new Rect(0, 0, rowWidth, height));
    return chips;
  }

  /// <summary>Measures a chip as a platform does: one line when the text fits, more lines when it does not.</summary>
  private sealed class TextMeasureHandler(string text) : IViewHandler
  {
    private const double CharacterWidth = 7.3;
    private const double SidePadding = 26;

    public Size Measured { get; private set; }

    public bool HasContainer { get; set; }

    public object? ContainerView => null;

    public object? PlatformView => null;

    public IView? VirtualView { get; private set; }

    IElement? IElementHandler.VirtualView => VirtualView;

    public IMauiContext? MauiContext => null;

    public static TextMeasureHandler Of(View view) => (TextMeasureHandler)view.Handler!;

    public Size GetDesiredSize(double widthConstraint, double heightConstraint)
    {
      var textWidth = text.Length * CharacterWidth;
      var lines = Math.Max(1, Math.Ceiling(textWidth / (widthConstraint - SidePadding)));
      return Measured = new Size(Math.Min(textWidth + SidePadding, widthConstraint), lines * LineHeight);
    }

    public void SetVirtualView(IElement view) => VirtualView = (IView)view;

    public void SetMauiContext(IMauiContext mauiContext)
    {
    }

    public void PlatformArrange(Rect frame)
    {
    }

    public void UpdateValue(string property)
    {
    }

    public void Invoke(string command, object? args = null)
    {
    }

    public void DisconnectHandler()
    {
    }
  }
}
