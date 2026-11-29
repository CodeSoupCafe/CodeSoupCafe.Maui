namespace CodeSoupCafe.Maui.AgentUI.Catalog.Basic;

/// <summary>Property names of the A2UI v1.0 basic catalog.</summary>
public static class BasicProperty
{
  public const string Text = "text";
  public const string Variant = "variant";
  public const string Url = "url";
  public const string PosterUrl = "posterUrl";
  public const string Description = "description";
  public const string Fit = "fit";
  public const string Name = "name";
  public const string SvgPath = "svgPath";
  public const string Children = "children";
  public const string Child = "child";
  public const string Justify = "justify";
  public const string Align = "align";
  public const string Direction = "direction";
  public const string Tabs = "tabs";
  public const string Title = "title";
  public const string Trigger = "trigger";
  public const string Content = "content";
  public const string Axis = "axis";
  public const string Action = "action";
  public const string Label = "label";
  public const string Value = "value";
  public const string Placeholder = "placeholder";
  public const string Options = "options";
  public const string DisplayStyle = "displayStyle";
  public const string Filterable = "filterable";
  public const string Minimum = "min";
  public const string Maximum = "max";
  public const string Steps = "steps";
  public const string EnableDate = "enableDate";
  public const string EnableTime = "enableTime";
}

/// <summary>Enum values of the basic catalog that change how a component draws.</summary>
public static class BasicValue
{
  public const string Default = "default";
  public const string Caption = "caption";
  public const string Primary = "primary";
  public const string Borderless = "borderless";
  public const string Vertical = "vertical";
  public const string Horizontal = "horizontal";
  public const string Stretch = "stretch";
  public const string LongText = "longText";
  public const string Number = "number";
  public const string Obscured = "obscured";
  public const string MultipleSelection = "multipleSelection";
  public const string Chips = "chips";
  public const string Avatar = "avatar";
}

/// <summary>Catalog icon names the stock adapters draw for themselves.</summary>
public static class BasicIconName
{
  public const string Play = "play";
  public const string Search = "search";
}

/// <summary>Component names of the basic catalog.</summary>
public static class BasicComponent
{
  public const string Text = "Text";
  public const string Image = "Image";
  public const string Icon = "Icon";
  public const string Video = "Video";
  public const string AudioPlayer = "AudioPlayer";
  public const string Row = "Row";
  public const string Column = "Column";
  public const string List = "List";
  public const string Card = "Card";
  public const string Tabs = "Tabs";
  public const string Modal = "Modal";
  public const string Divider = "Divider";
  public const string Button = "Button";
  public const string TextField = "TextField";
  public const string CheckBox = "CheckBox";
  public const string ChoicePicker = "ChoicePicker";
  public const string Slider = "Slider";
  public const string DateTimeInput = "DateTimeInput";
}

/// <summary>Stock colors and sizes. The renderer owns the look, because A2UI v1.0 sends no theme.</summary>
public static class BasicTheme
{
  public const double Spacing = 8;
  public const double CardPadding = 16;
  public const double CardCornerRadius = 12;
  public const double ButtonCornerRadius = 8;
  public const double IconSize = 24;
  public const double CaptionFontSize = 12;
  public const double SaveSpinnerSize = 12;
  public const double ChipCornerRadius = 16;

  public static Color TextLight { get; } = Color.FromArgb("#202124");
  public static Color TextDark { get; } = Color.FromArgb("#E8EAED");
  public static Color MutedLight { get; } = Color.FromArgb("#5F6368");
  public static Color MutedDark { get; } = Color.FromArgb("#9AA0A6");
  public static Color PrimaryLight { get; } = Color.FromArgb("#1A73E8");
  public static Color PrimaryDark { get; } = Color.FromArgb("#8AB4F8");
  public static Color OnPrimaryLight { get; } = Color.FromArgb("#FFFFFF");
  public static Color OnPrimaryDark { get; } = Color.FromArgb("#202124");
  public static Color CardLight { get; } = Color.FromArgb("#FFFFFF");
  public static Color CardDark { get; } = Color.FromArgb("#2D2E31");
  public static Color OutlineLight { get; } = Color.FromArgb("#DADCE0");
  public static Color OutlineDark { get; } = Color.FromArgb("#5F6368");
  public static Color PlaceholderLight { get; } = Color.FromArgb("#EEEEEE");
  public static Color PlaceholderDark { get; } = Color.FromArgb("#3C4043");
  public static Color ErrorLight { get; } = Color.FromArgb("#D93025");
  public static Color ErrorDark { get; } = Color.FromArgb("#F28B82");
  public static Color WarningLight { get; } = Color.FromArgb("#B06000");
  public static Color WarningDark { get; } = Color.FromArgb("#FDD663");
  public const double DisabledOpacity = 0.5;
}
