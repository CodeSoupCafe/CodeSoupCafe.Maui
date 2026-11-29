namespace CodeSoupCafe.Maui.AgentUI.Catalog.Library;

using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Catalogs;
using CodeSoupCafe.A2UI.Core.Surfaces;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.Controls;

/// <summary>Schema helpers shared by the common control adapters.</summary>
internal static class CommonSchema
{
  public static JsonObject Reference(string commonType, string description) =>
    new() { ["$ref"] = $"common_types.json#/$defs/{commonType}", ["description"] = description };

  public static JsonObject Weight() => new() { ["$ref"] = "#/$defs/Weight" };

  public static JsonObject Icon(string description)
  {
    var icon = (JsonObject)BasicCatalogDocument.ComponentDefinition(BasicComponent.Icon)["properties"]![BasicProperty.Name]!.DeepClone();
    icon["description"] = description;
    return icon;
  }
}

/// <summary>Chip on ChipView: text, an optional icon, a two-way selected value, and an action on tap.</summary>
public sealed class ChipAdapter : ComponentAdapter<ChipAdapter.ChipField>
{
  private static readonly Lazy<JsonObject> ChipSchema = new(BuildSchema);

  public override string ComponentName => LibraryComponent.Chip;

  public override JsonObject Schema => (JsonObject)ChipSchema.Value.DeepClone();

  protected override ChipField CreateView(ComponentContext context)
  {
    var view = new ChipField();

    // A tap flips the bound value, then runs the action. A read-only surface takes no tap (InputTransparent), so nothing runs here.
    view.Chip.Tapped += (_, _) =>
    {
      if (context.Node[BasicProperty.Value] is not null)
      {
        var selected = !view.Chip.IsSelected;
        view.Chip.IsSelected = selected;
        context.Write(BasicProperty.Value, JsonValue.Create(selected));
        context.Commit(BasicProperty.Value);
      }

      if (context.Node[BasicProperty.Action] is not null)
      {
        context.RunAction(BasicProperty.Action);
      }
    };
    return view;
  }

  protected override void UpdateView(ChipField view, ComponentContext context)
  {
    view.Chip.Text = context.String(BasicProperty.Text);
    view.Chip.IconSource = IconSvg.FromIconName(context.Node[LibraryProperty.Icon], context);
    view.Chip.IsSelected = context.Boolean(BasicProperty.Value);
  }

  private static JsonObject BuildSchema() => new()
  {
    ["type"] = "object",
    ["description"] = "A small rounded chip with text and an optional icon. With a bound value, a tap flips it. The action runs on each tap.",
    ["properties"] = new JsonObject
    {
      ["component"] = new JsonObject { ["const"] = LibraryComponent.Chip },
      [BasicProperty.Text] = CommonSchema.Reference("DynamicString", "The chip text."),
      [LibraryProperty.Icon] = CommonSchema.Icon("An optional icon before the text."),
      [BasicProperty.Value] = CommonSchema.Reference("DynamicBoolean", "Two-way. True shows the chip selected; a tap flips it."),
      [BasicProperty.Action] = CommonSchema.Reference("Action", "Runs on each tap."),
      ["weight"] = CommonSchema.Weight(),
    },
    ["required"] = new JsonArray("component", BasicProperty.Text),
  };

  /// <summary>The chip with its save state beside it.</summary>
  public sealed class ChipField : HorizontalStackLayout, IEditableView, ISaveStateView
  {
    public ChipField()
    {
      Spacing = BasicTheme.Spacing;
      Children.Add(Chip);
      Children.Add(SaveState);
    }

    public ChipView Chip { get; } = new();

    public SaveStateIndicator SaveState { get; } = new() { VerticalOptions = LayoutOptions.Center };

    public void ShowSaveState(SurfaceSaveState state) => SaveState.Show(state);

    public void ShowReadOnly(bool isReadOnly) => InputTransparent = isReadOnly;
  }
}

/// <summary>Stepper on StepperView: a caption, the value, and minus and plus buttons. The value is two-way and each tap commits.</summary>
public sealed class StepperAdapter : ComponentAdapter<StepperAdapter.StepperField>
{
  private static readonly Lazy<JsonObject> StepperSchema = new(BuildSchema);

  public override string ComponentName => LibraryComponent.Stepper;

  public override JsonObject Schema => (JsonObject)StepperSchema.Value.DeepClone();

  protected override StepperField CreateView(ComponentContext context)
  {
    var view = new StepperField();
    view.ValueChanged += (_, e) =>
    {
      context.Write(BasicProperty.Value, JsonValue.Create(e.NewValue));
      context.Commit(BasicProperty.Value);
    };
    return view;
  }

  protected override void UpdateView(StepperField view, ComponentContext context)
  {
    var minimum = context.LiteralNumber(BasicProperty.Minimum) ?? 0;
    var maximum = context.LiteralNumber(BasicProperty.Maximum) is { } declared && declared > minimum ? declared : minimum + StepperView.DefaultMaximumSpan;
    view.Increment = context.LiteralNumber(LibraryProperty.Step) is { } step && step > 0 ? step : 1;
    view.Minimum = minimum;
    view.Maximum = maximum;
    view.Label = context.String(BasicProperty.Label);
    view.Value = Math.Clamp(context.Number(BasicProperty.Value) ?? minimum, minimum, maximum);
  }

  private static JsonObject BuildSchema() => new()
  {
    ["type"] = "object",
    ["description"] = "A number with minus and plus buttons. Each tap changes the value by step.",
    ["properties"] = new JsonObject
    {
      ["component"] = new JsonObject { ["const"] = LibraryComponent.Stepper },
      [BasicProperty.Label] = CommonSchema.Reference("DynamicString", "The caption before the value."),
      [BasicProperty.Value] = CommonSchema.Reference("DynamicNumber", "Two-way. The current value."),
      [BasicProperty.Minimum] = new JsonObject { ["type"] = "number", ["description"] = "The lowest value. Default 0." },
      [BasicProperty.Maximum] = new JsonObject { ["type"] = "number", ["description"] = "The highest value. Default min + 100." },
      [LibraryProperty.Step] = new JsonObject { ["type"] = "number", ["description"] = "The change per tap. Default 1." },
      ["weight"] = CommonSchema.Weight(),
    },
    ["required"] = new JsonArray("component", BasicProperty.Value),
  };

  /// <summary>The library stepper with the check message and the save state under it.</summary>
  public sealed class StepperField : StepperView, ICheckableView, IEditableView, ISaveStateView
  {
    public StepperField()
    {
      Children.Add(Message);
      Children.Add(SaveState);
    }

    public CheckMessageLabel Message { get; } = new();

    public SaveStateIndicator SaveState { get; } = new();

    public void ShowSaveState(SurfaceSaveState state) => SaveState.Show(state);

    public void ShowChecks(CheckOutcome outcome) => Message.Show(outcome);

    public void ShowReadOnly(bool isReadOnly) => InputTransparent = isReadOnly;
  }
}

/// <summary>ProgressBar on ProgressBarView: a caption, a bar from 0 to 1, and the percent. Display only.</summary>
public sealed class ProgressBarAdapter : ComponentAdapter<ProgressBarView>
{
  private static readonly Lazy<JsonObject> ProgressBarSchema = new(BuildSchema);

  public override string ComponentName => LibraryComponent.ProgressBar;

  public override JsonObject Schema => (JsonObject)ProgressBarSchema.Value.DeepClone();

  protected override ProgressBarView CreateView(ComponentContext context) => new() { IsPercentShown = true };

  protected override void UpdateView(ProgressBarView view, ComponentContext context)
  {
    view.Label = context.String(BasicProperty.Label);
    view.Progress = context.Number(BasicProperty.Value) ?? 0;
  }

  private static JsonObject BuildSchema() => new()
  {
    ["type"] = "object",
    ["description"] = "A progress bar with its percent. The value is 0 to 1.",
    ["properties"] = new JsonObject
    {
      ["component"] = new JsonObject { ["const"] = LibraryComponent.ProgressBar },
      [BasicProperty.Label] = CommonSchema.Reference("DynamicString", "The caption over the bar."),
      [BasicProperty.Value] = CommonSchema.Reference("DynamicNumber", "The progress, 0 to 1."),
      ["weight"] = CommonSchema.Weight(),
    },
    ["required"] = new JsonArray("component", BasicProperty.Value),
  };
}

/// <summary>Loading on LoadingOverlay: an inline spinner with a message while active is true. Display only.</summary>
public sealed class LoadingAdapter : ComponentAdapter<LoadingOverlay>
{
  private static readonly Lazy<JsonObject> LoadingSchema = new(BuildSchema);

  public override string ComponentName => LibraryComponent.Loading;

  public override JsonObject Schema => (JsonObject)LoadingSchema.Value.DeepClone();

  protected override LoadingOverlay CreateView(ComponentContext context) => new();

  protected override void UpdateView(LoadingOverlay view, ComponentContext context)
  {
    view.Message = context.String(BasicProperty.Text);
    view.IsLoading = context.Boolean(LibraryProperty.Active, defaultValue: true);
  }

  private static JsonObject BuildSchema() => new()
  {
    ["type"] = "object",
    ["description"] = "A spinner with a message, shown while active is true. Bind active to data to hide it when work ends.",
    ["properties"] = new JsonObject
    {
      ["component"] = new JsonObject { ["const"] = LibraryComponent.Loading },
      [BasicProperty.Text] = CommonSchema.Reference("DynamicString", "The message beside the spinner."),
      [LibraryProperty.Active] = CommonSchema.Reference("DynamicBoolean", "False hides the spinner. Default true."),
      ["weight"] = CommonSchema.Weight(),
    },
    ["required"] = new JsonArray("component"),
  };
}
