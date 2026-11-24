namespace CodeSoupCafe.Maui.AgentUI.Catalog.Basic;

using System.Globalization;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Surfaces;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using Microsoft.Maui.Controls.Shapes;

/// <summary>A tappable border around any child component. It runs its action and raises Activated, so a Modal can open from it.</summary>
public sealed class ButtonAdapter : ComponentAdapter<ButtonAdapter.ButtonView>
{
  private const float PrimaryTintLight = 0.15f;
  private const float PrimaryTintDark = 0.25f;

  // Each variant is a look; an unknown variant draws as the default one.
  private static readonly IReadOnlyDictionary<string, Action<ButtonView>> Looks = new Dictionary<string, Action<ButtonView>>(StringComparer.Ordinal)
  {
    [BasicValue.Primary] = view =>
    {
      view.StrokeThickness = 1;
      view.SetAppThemeColor(VisualElement.BackgroundColorProperty, BasicTheme.PrimaryLight.WithAlpha(PrimaryTintLight), BasicTheme.PrimaryDark.WithAlpha(PrimaryTintDark));
      view.SetAppTheme<Brush>(Border.StrokeProperty, new SolidColorBrush(BasicTheme.PrimaryLight), new SolidColorBrush(BasicTheme.PrimaryDark));
    },
    [BasicValue.Borderless] = view =>
    {
      view.StrokeThickness = 0;
      view.BackgroundColor = Colors.Transparent;
    },
    [BasicValue.Default] = view =>
    {
      view.StrokeThickness = 1;
      view.BackgroundColor = Colors.Transparent;
      view.SetAppTheme<Brush>(Border.StrokeProperty, new SolidColorBrush(BasicTheme.OutlineLight), new SolidColorBrush(BasicTheme.OutlineDark));
    },
  };

  public override string ComponentName => BasicComponent.Button;

  protected override ButtonView CreateView(ComponentContext context)
  {
    var button = new ButtonView();
    button.Activated += (_, _) => context.RunAction(BasicProperty.Action);
    return button;
  }

  protected override void UpdateView(ButtonView view, ComponentContext context)
  {
    var child = context.Child(BasicProperty.Child)?.View;
    ViewPlacement.SetContent(view, child);
    Looks.GetValueOrDefault(context.Literal(BasicProperty.Variant) ?? BasicValue.Default, Looks[BasicValue.Default])(view);

    // The visible child text is the inferred name; an explicit @accessibility label overrides it.
    SemanticProperties.SetDescription(view, AccessibilityDecorator.TextOf(child));
    view.IsReadOnlyBlocked = context.Surface.IsReadOnly && !context.IsViewingAction(BasicProperty.Action);
  }

  /// <summary>A failed check disables the button, as the spec requires. So does a read-only surface, unless the action only views.</summary>
  public sealed class ButtonView : Border, IActivatableView, ICheckableView
  {
    private bool isCheckValid = true;
    private bool isReadOnlyBlocked;

    public ButtonView()
    {
      Padding = new Thickness(BasicTheme.CardPadding, BasicTheme.Spacing + 2);
      StrokeShape = new RoundRectangle { CornerRadius = BasicTheme.ButtonCornerRadius };
      HorizontalOptions = LayoutOptions.Start;
      var tap = new TapGestureRecognizer();
      tap.Tapped += (_, _) => Activate();
      GestureRecognizers.Add(tap);
    }

    public event EventHandler? Activated;

    /// <summary>True on a read-only surface when the action is not a viewing function.</summary>
    public bool IsReadOnlyBlocked
    {
      get => isReadOnlyBlocked;
      set
      {
        isReadOnlyBlocked = value;
        ApplyEnabled();
      }
    }

    /// <summary>True while this button is the trigger of a Modal. Opening a Modal only views, so a read-only surface keeps it usable; its own action still does not run.</summary>
    public bool OpensModal => Parent is ModalAdapter.ModalView;

    public void Activate()
    {
      if (IsEnabled)
      {
        Activated?.Invoke(this, EventArgs.Empty);
      }
    }

    protected override void OnParentSet()
    {
      base.OnParentSet();
      ApplyEnabled();
    }

    public void ShowChecks(CheckOutcome outcome)
    {
      isCheckValid = outcome.IsValid;
      ApplyEnabled();
    }

    private void ApplyEnabled()
    {
      var isEnabled = isCheckValid && (!isReadOnlyBlocked || OpensModal);
      IsEnabled = isEnabled;
      Opacity = isEnabled ? 1 : BasicTheme.DisabledOpacity;
    }
  }
}

/// <summary>A check box and its label. The value is two-way.</summary>
public sealed class CheckBoxAdapter : ComponentAdapter<CheckBoxAdapter.CheckBoxRow>
{
  public override string ComponentName => BasicComponent.CheckBox;

  protected override CheckBoxRow CreateView(ComponentContext context)
  {
    var row = new CheckBoxRow();
    row.Box.CheckedChanged += (_, e) =>
    {
      context.Write(BasicProperty.Value, JsonValue.Create(e.Value));
      context.Commit(BasicProperty.Value);
    };
    return row;
  }

  protected override void UpdateView(CheckBoxRow view, ComponentContext context)
  {
    view.Caption.Text = context.String(BasicProperty.Label);
    view.Box.IsChecked = context.Boolean(BasicProperty.Value);
  }

  /// <summary>The box and caption on one line, and the check message under them.</summary>
  public sealed class CheckBoxRow : VerticalStackLayout, ICheckableView, IEditableView, ISaveStateView
  {
    public CheckBoxRow()
    {
      var line = new HorizontalStackLayout { Spacing = BasicTheme.Spacing };
      Caption.VerticalOptions = LayoutOptions.Center;
      var tap = new TapGestureRecognizer();
      tap.Tapped += (_, _) => Box.IsChecked = !Box.IsChecked;
      Caption.GestureRecognizers.Add(tap);
      line.Children.Add(Box);
      line.Children.Add(Caption);
      Children.Add(line);
      Children.Add(Message);
      Children.Add(SaveState);
    }

    public CheckBox Box { get; } = new();

    public Label Caption { get; } = new();

    public CheckMessageLabel Message { get; } = new();

    public SaveStateIndicator SaveState { get; } = new();

    public void ShowSaveState(SurfaceSaveState state) => SaveState.Show(state);

    public void ShowChecks(CheckOutcome outcome) => Message.Show(outcome);

    public void ShowReadOnly(bool isReadOnly) => InputTransparent = isReadOnly;
  }
}

/// <summary>A label over an Entry, or an Editor for long text. The value is two-way.</summary>
public sealed class TextFieldAdapter : ComponentAdapter<TextFieldAdapter.TextFieldView>
{
  private const string DefaultVariant = "shortText";
  private const double LongTextMinimumHeight = 80;

  public override string ComponentName => BasicComponent.TextField;

  protected override TextFieldView CreateView(ComponentContext context) => new();

  protected override void UpdateView(TextFieldView view, ComponentContext context)
  {
    var variant = context.Literal(BasicProperty.Variant) ?? DefaultVariant;
    var input = view.InputFor(variant, () => CreateInput(variant, context));
    view.Caption.Text = context.String(BasicProperty.Label);
    view.Caption.IsVisible = !string.IsNullOrEmpty(view.Caption.Text);
    SemanticProperties.SetDescription(input, view.Caption.Text);
    input.Placeholder = context.String(BasicProperty.Placeholder);
    var value = context.String(BasicProperty.Value) ?? string.Empty;
    if (input.Text != value)
    {
      input.Text = value;
    }
  }

  private static InputView CreateInput(string variant, ComponentContext context)
  {
    InputView input = variant == BasicValue.LongText
      ? new Editor { AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = LongTextMinimumHeight }
      : new Entry { IsPassword = variant == BasicValue.Obscured, Keyboard = variant == BasicValue.Number ? Keyboard.Numeric : Keyboard.Default };
    input.TextChanged += (_, e) => context.Write(BasicProperty.Value, JsonValue.Create(e.NewTextValue ?? string.Empty));

    // The edit is done on Enter or when the field loses focus, never on each key.
    input.Unfocused += (_, _) => context.Commit(BasicProperty.Value);
    if (input is Entry entry)
    {
      entry.Completed += (_, _) => context.Commit(BasicProperty.Value);
    }

    return input;
  }

  public sealed class TextFieldView : VerticalStackLayout, ICheckableView, IAccessibilityTargetView, IEditableView, ISaveStateView
  {
    private InputView? input;
    private string? inputVariant;

    public TextFieldView()
    {
      Spacing = BasicTheme.Spacing / 2;
      Caption.FontSize = BasicTheme.CaptionFontSize;
      Caption.SetAppThemeColor(Label.TextColorProperty, BasicTheme.MutedLight, BasicTheme.MutedDark);
      Children.Add(Caption);
      Children.Add(Message);
      Children.Add(SaveState);
    }

    public Label Caption { get; } = new();

    public CheckMessageLabel Message { get; } = new();

    public SaveStateIndicator SaveState { get; } = new();

    public void ShowSaveState(SurfaceSaveState state) => SaveState.Show(state);

    public InputView? Input => input;

    /// <summary>A screen reader focuses the input, not the stack around it.</summary>
    public View AccessibilityTarget => (View?)input ?? this;

    public void ShowChecks(CheckOutcome outcome) => Message.Show(outcome);

    /// <summary>A read-only input keeps its text, which can still be selected and copied.</summary>
    public void ShowReadOnly(bool isReadOnly)
    {
      if (input is not null)
      {
        input.IsReadOnly = isReadOnly;
      }
    }

    /// <summary>The input for the variant. A new variant swaps the control.</summary>
    public InputView InputFor(string variant, Func<InputView> create)
    {
      if (input is not null && inputVariant == variant)
      {
        return input;
      }

      if (input is not null)
      {
        Children.Remove(input);
      }

      input = create();
      inputVariant = variant;
      Children.Insert(Children.IndexOf(Message), input);
      return input;
    }
  }
}

/// <summary>A labeled slider. With steps, the value snaps to the divisions. The value is two-way.</summary>
public sealed class SliderAdapter : ComponentAdapter<SliderAdapter.SliderView>
{
  public override string ComponentName => BasicComponent.Slider;

  protected override SliderView CreateView(ComponentContext context)
  {
    var view = new SliderView();
    view.Control.ValueChanged += (_, e) =>
    {
      var snapped = view.Snap(e.NewValue);
      if (snapped != e.NewValue)
      {
        view.Control.Value = snapped;
        return;
      }

      context.Write(BasicProperty.Value, JsonValue.Create(snapped));

      // A change with no drag, such as a screen reader step, is done at once.
      if (!view.IsDragging)
      {
        context.Commit(BasicProperty.Value);
      }
    };
    view.Control.DragStarted += (_, _) => view.IsDragging = true;
    view.Control.DragCompleted += (_, _) =>
    {
      view.IsDragging = false;
      context.Commit(BasicProperty.Value);
    };
    return view;
  }

  protected override void UpdateView(SliderView view, ComponentContext context)
  {
    var minimum = context.LiteralNumber(BasicProperty.Minimum) ?? 0;
    var maximum = context.LiteralNumber(BasicProperty.Maximum) is { } declared && declared > minimum ? declared : minimum + 1;
    view.SetRange(minimum, maximum, context.LiteralNumber(BasicProperty.Steps));
    view.Caption.Text = context.String(BasicProperty.Label);
    view.Caption.IsVisible = !string.IsNullOrEmpty(view.Caption.Text);
    view.Control.Value = view.Snap(Math.Clamp(context.Number(BasicProperty.Value) ?? minimum, minimum, maximum));
  }

  public sealed class SliderView : VerticalStackLayout, ICheckableView, IEditableView, ISaveStateView
  {
    private double? stepSize;

    public SliderView()
    {
      Children.Add(Caption);
      Children.Add(Control);
      Children.Add(Message);
      Children.Add(SaveState);
    }

    public Label Caption { get; } = new();

    public Slider Control { get; } = new();

    /// <summary>True between DragStarted and DragCompleted.</summary>
    public bool IsDragging { get; set; }

    public CheckMessageLabel Message { get; } = new();

    public SaveStateIndicator SaveState { get; } = new();

    public void ShowSaveState(SurfaceSaveState state) => SaveState.Show(state);

    public void ShowChecks(CheckOutcome outcome) => Message.Show(outcome);

    public void ShowReadOnly(bool isReadOnly) => InputTransparent = isReadOnly;

    // MAUI rejects a minimum above the maximum, so the order of the two writes depends on the direction.
    public void SetRange(double minimum, double maximum, double? steps)
    {
      if (minimum >= Control.Maximum)
      {
        Control.Maximum = maximum;
        Control.Minimum = minimum;
      }
      else
      {
        Control.Minimum = minimum;
        Control.Maximum = maximum;
      }

      stepSize = steps is > 0 ? (maximum - minimum) / steps.Value : null;
    }

    public double Snap(double value) =>
      stepSize is { } step ? Control.Minimum + (Math.Round((value - Control.Minimum) / step) * step) : value;
  }
}

/// <summary>A date picker, a time picker, or both. The value is an ISO 8601 wall-clock string with no offset. With neither flag set, both show.</summary>
public sealed class DateTimeInputAdapter : ComponentAdapter<DateTimeInputAdapter.DateTimeInputView>
{
  public override string ComponentName => BasicComponent.DateTimeInput;

  protected override DateTimeInputView CreateView(ComponentContext context)
  {
    var view = new DateTimeInputView();
    view.DateControl.DateSelected += (_, _) =>
    {
      context.Write(BasicProperty.Value, JsonValue.Create(view.FormatValue()));
      context.Commit(BasicProperty.Value);
    };
    view.TimeControl.PropertyChanged += (_, e) =>
    {
      if (e.PropertyName == TimePicker.TimeProperty.PropertyName)
      {
        context.Write(BasicProperty.Value, JsonValue.Create(view.FormatValue()));
        context.Commit(BasicProperty.Value);
      }
    };
    return view;
  }

  protected override void UpdateView(DateTimeInputView view, ComponentContext context)
  {
    var enableDate = context.Boolean(BasicProperty.EnableDate);
    var enableTime = context.Boolean(BasicProperty.EnableTime);
    view.ShowsDate = enableDate || !enableTime;
    view.ShowsTime = enableTime || !enableDate;
    view.Caption.Text = context.String(BasicProperty.Label);
    view.Caption.IsVisible = !string.IsNullOrEmpty(view.Caption.Text);
    view.SetRange(context.String(BasicProperty.Minimum), context.String(BasicProperty.Maximum));
    view.ApplyValue(context.String(BasicProperty.Value));
  }

  public sealed class DateTimeInputView : VerticalStackLayout, ICheckableView, IEditableView, ISaveStateView
  {
    private const string DateFormat = "yyyy-MM-dd";
    private const string TimeFormat = "HH:mm:ss";
    private const string DateTimeFormat = "yyyy-MM-dd'T'HH:mm:ss";

    private static readonly string[] TimeFormats = [@"hh\:mm\:ss", @"hh\:mm", @"hh\:mm\:ss\.FFFFFFF"];

    public DateTimeInputView()
    {
      var pickers = new HorizontalStackLayout { Spacing = BasicTheme.Spacing };
      pickers.Children.Add(DateControl);
      pickers.Children.Add(TimeControl);
      Children.Add(Caption);
      Children.Add(pickers);
      Children.Add(Message);
      Children.Add(SaveState);
    }

    public Label Caption { get; } = new();

    public CheckMessageLabel Message { get; } = new();

    public SaveStateIndicator SaveState { get; } = new();

    public void ShowSaveState(SurfaceSaveState state) => SaveState.Show(state);

    public DatePicker DateControl { get; } = new();

    public TimePicker TimeControl { get; } = new();

    public bool ShowsDate
    {
      get => DateControl.IsVisible;
      set => DateControl.IsVisible = value;
    }

    public bool ShowsTime
    {
      get => TimeControl.IsVisible;
      set => TimeControl.IsVisible = value;
    }

    public void ShowChecks(CheckOutcome outcome) => Message.Show(outcome);

    public void ShowReadOnly(bool isReadOnly) => InputTransparent = isReadOnly;

    public static bool TryParseDate(string? text, out DateTime date) =>
      DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out date);

    // MAUI rejects a minimum above the maximum, so a range that moves up sets the maximum first.
    public void SetRange(string? minimumText, string? maximumText)
    {
      var hasMinimum = TryParseDate(minimumText, out var minimum);
      var hasMaximum = TryParseDate(maximumText, out var maximum);
      var currentMaximum = (DateTime?)DateControl.MaximumDate ?? DateTime.MaxValue;
      if (hasMaximum && hasMinimum && minimum > currentMaximum)
      {
        DateControl.MaximumDate = maximum;
        DateControl.MinimumDate = minimum;
        return;
      }

      if (hasMinimum)
      {
        DateControl.MinimumDate = minimum;
      }

      if (hasMaximum)
      {
        DateControl.MaximumDate = maximum;
      }
    }

    public string FormatValue()
    {
      var date = ((DateTime?)DateControl.Date ?? DateTime.Today).Date;
      var time = (TimeSpan?)TimeControl.Time ?? TimeSpan.Zero;
      return (ShowsDate, ShowsTime) switch
      {
        (true, true) => date.Add(time).ToString(DateTimeFormat, CultureInfo.InvariantCulture),
        (true, false) => date.ToString(DateFormat, CultureInfo.InvariantCulture),
        _ => DateTime.Today.Add(time).ToString(TimeFormat, CultureInfo.InvariantCulture),
      };
    }

    // A date-time sets both pickers; a bare time sets only the time picker.
    public void ApplyValue(string? value)
    {
      if (string.IsNullOrWhiteSpace(value))
      {
        return;
      }

      if (TimeSpan.TryParseExact(value, TimeFormats, CultureInfo.InvariantCulture, out var timeOnly))
      {
        TimeControl.Time = timeOnly;
        return;
      }

      if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dateTime))
      {
        var local = dateTime.Kind == DateTimeKind.Utc ? dateTime.ToLocalTime() : dateTime;
        DateControl.Date = local.Date;
        TimeControl.Time = local.TimeOfDay;
      }
    }
  }
}

/// <summary>Options as check boxes, radio buttons, or chips, with an optional filter. The value is a two-way string list.</summary>
public sealed class ChoicePickerAdapter : ComponentAdapter<ChoicePickerAdapter.ChoicePickerView>
{
  public override string ComponentName => BasicComponent.ChoicePicker;

  protected override ChoicePickerView CreateView(ComponentContext context)
  {
    var view = new ChoicePickerView();
    view.SelectionChanged += (_, selected) =>
    {
      context.Write(BasicProperty.Value, new JsonArray(selected.Select(value => (JsonNode?)JsonValue.Create(value)).ToArray()));
      context.Commit(BasicProperty.Value);
    };
    return view;
  }

  protected override void UpdateView(ChoicePickerView view, ComponentContext context)
  {
    var options = (context.Node[BasicProperty.Options] as JsonArray ?? [])
      .OfType<JsonObject>()
      .Select(option => new ChoiceOption(option[BasicProperty.Value]?.GetValue<string>() ?? string.Empty, context.ResolveString(option[BasicProperty.Label]) ?? string.Empty))
      .ToArray();
    view.Caption.Text = context.String(BasicProperty.Label);
    view.Caption.IsVisible = !string.IsNullOrEmpty(view.Caption.Text);
    view.Show(
      options,
      context.Literal(BasicProperty.Variant) == BasicValue.MultipleSelection,
      context.Literal(BasicProperty.DisplayStyle) == BasicValue.Chips,
      context.Boolean(BasicProperty.Filterable),
      context.StringList(BasicProperty.Value));
  }

  public sealed record ChoiceOption(string Value, string Label);

  public sealed class ChoicePickerView : VerticalStackLayout, ICheckableView, IEditableView, ISaveStateView
  {
    private readonly string groupName = Guid.NewGuid().ToString("N");
    private readonly HorizontalStackLayout filterRow = new() { Spacing = BasicTheme.Spacing, IsVisible = false };
    private readonly Entry filter = new() { HorizontalOptions = LayoutOptions.Fill };
    private readonly List<ChoiceRow> rows = [];
    private Layout optionsLayout = new VerticalStackLayout();
    private IReadOnlyList<ChoiceOption> options = [];
    private HashSet<string> selected = new(StringComparer.Ordinal);
    private string signature = string.Empty;
    private bool isMultiple;
    private bool isSyncing;

    public ChoicePickerView()
    {
      Spacing = BasicTheme.Spacing / 2;
      filterRow.Children.Add(IconPath.CreateMaterial(BasicIconName.Search));
      filterRow.Children.Add(filter);
      filter.TextChanged += (_, _) => ApplyFilter();
      Children.Add(Caption);
      Children.Add(filterRow);
      Children.Add(optionsLayout);
      Children.Add(Message);
      Children.Add(SaveState);
    }

    /// <summary>Raised with the option values in option order when the user changes the selection.</summary>
    public event EventHandler<IReadOnlyList<string>>? SelectionChanged;

    public Label Caption { get; } = new();

    public CheckMessageLabel Message { get; } = new();

    public SaveStateIndicator SaveState { get; } = new();

    public void ShowSaveState(SurfaceSaveState state) => SaveState.Show(state);

    public void ShowChecks(CheckOutcome outcome) => Message.Show(outcome);

    // The filter only narrows what shows, so it stays usable; the options take no input.
    public void ShowReadOnly(bool isReadOnly) => optionsLayout.InputTransparent = isReadOnly;

    public IReadOnlyCollection<string> Selected => selected;

    public void Show(IReadOnlyList<ChoiceOption> choices, bool multiple, bool chips, bool filterable, IReadOnlyList<string> value)
    {
      filterRow.IsVisible = filterable;
      var nextSignature = string.Join('\u001f', choices.Select(choice => choice.Value + '\u001e' + choice.Label)) + $"|{multiple}|{chips}";
      if (nextSignature != signature)
      {
        signature = nextSignature;
        options = choices;
        isMultiple = multiple;
        Rebuild(chips);
      }

      selected = value.ToHashSet(StringComparer.Ordinal);
      SyncRows();
      ApplyFilter();
    }

    // The checks set here are not user input, so their events are ignored, even when one throws.
    private void SyncRows()
    {
      isSyncing = true;
      try
      {
        foreach (var row in rows)
        {
          row.SetChecked(selected.Contains(row.Option.Value));
        }
      }
      finally
      {
        isSyncing = false;
      }
    }

    private void Rebuild(bool chips)
    {
      rows.Clear();
      var next = chips ? new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap } : (Layout)new VerticalStackLayout();
      foreach (var option in options)
      {
        var row = chips ? ChoiceRow.Chip(option, this) : isMultiple ? ChoiceRow.Check(option, this) : ChoiceRow.Radio(option, groupName, this);
        rows.Add(row);
        next.Children.Add(row.View);
      }

      Children.Remove(optionsLayout);
      optionsLayout = next;
      Children.Insert(Children.IndexOf(Message), optionsLayout);
    }

    private void OnRowToggled(ChoiceOption option, bool isChecked)
    {
      if (isSyncing)
      {
        return;
      }

      if (isMultiple)
      {
        if (isChecked)
        {
          selected.Add(option.Value);
        }
        else
        {
          selected.Remove(option.Value);
        }
      }
      else if (isChecked)
      {
        selected = new HashSet<string>(StringComparer.Ordinal) { option.Value };
      }
      else
      {
        return;
      }

      SyncRows();
      SelectionChanged?.Invoke(this, options.Where(choice => selected.Contains(choice.Value)).Select(choice => choice.Value).ToArray());
    }

    private void ApplyFilter()
    {
      var text = filterRow.IsVisible ? filter.Text : null;
      foreach (var row in rows)
      {
        row.View.IsVisible = string.IsNullOrEmpty(text) || row.Option.Label.Contains(text, StringComparison.CurrentCultureIgnoreCase);
      }
    }

    private sealed class ChoiceRow(ChoiceOption option, View view, Action<bool> setChecked)
    {
      private const float ChipTintLight = 0.15f;
      private const float ChipTintDark = 0.25f;

      public ChoiceOption Option { get; } = option;

      public View View { get; } = view;

      public void SetChecked(bool isChecked) => setChecked(isChecked);

      public static ChoiceRow Check(ChoiceOption option, ChoicePickerView owner)
      {
        var box = new CheckBox();
        box.CheckedChanged += (_, e) => owner.OnRowToggled(option, e.Value);
        var row = new HorizontalStackLayout { Spacing = BasicTheme.Spacing };
        row.Children.Add(box);
        row.Children.Add(new Label { Text = option.Label, VerticalOptions = LayoutOptions.Center });
        return new ChoiceRow(option, row, isChecked => box.IsChecked = isChecked);
      }

      public static ChoiceRow Radio(ChoiceOption option, string groupName, ChoicePickerView owner)
      {
        var radio = new RadioButton { Content = option.Label, GroupName = groupName };
        radio.CheckedChanged += (_, e) => owner.OnRowToggled(option, e.Value);
        return new ChoiceRow(option, radio, isChecked => radio.IsChecked = isChecked);
      }

      public static ChoiceRow Chip(ChoiceOption option, ChoicePickerView owner)
      {
        var chip = new Border
        {
          Padding = new Thickness(BasicTheme.CardPadding - 4, BasicTheme.Spacing - 2),
          Margin = new Thickness(0, 0, BasicTheme.Spacing, BasicTheme.Spacing),
          StrokeShape = new RoundRectangle { CornerRadius = BasicTheme.ChipCornerRadius },
          StrokeThickness = 1,
          Content = new Label { Text = option.Label },
        };
        var isOn = false;
        void Paint(bool on)
        {
          isOn = on;
          if (on)
          {
            chip.SetAppThemeColor(VisualElement.BackgroundColorProperty, BasicTheme.PrimaryLight.WithAlpha(ChipTintLight), BasicTheme.PrimaryDark.WithAlpha(ChipTintDark));
            chip.SetAppTheme<Brush>(Border.StrokeProperty, new SolidColorBrush(BasicTheme.PrimaryLight), new SolidColorBrush(BasicTheme.PrimaryDark));
          }
          else
          {
            chip.BackgroundColor = Colors.Transparent;
            chip.SetAppTheme<Brush>(Border.StrokeProperty, new SolidColorBrush(BasicTheme.OutlineLight), new SolidColorBrush(BasicTheme.OutlineDark));
          }
        }

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => owner.OnRowToggled(option, !isOn);
        chip.GestureRecognizers.Add(tap);
        Paint(false);
        return new ChoiceRow(option, chip, Paint);
      }
    }
  }
}
