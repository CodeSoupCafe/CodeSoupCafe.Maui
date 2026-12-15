namespace CodeSoupCafe.Maui.AgentUI.Catalog.Library;

using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.Graphics.Vector;

/// <summary>How a ToggleTabs title row fits a narrow view.</summary>
public enum ToggleTitleFit
{
  /// <summary>Titles show while there is room; with less room the buttons show icons only.</summary>
  Shrink = 0,

  /// <summary>Titles always show, in a row that scrolls.</summary>
  Scroll = 1,
}

/// <summary>App choices for the CodeSoupCafe catalog.</summary>
public sealed class CodeSoupCafeCatalogOptions
{
  /// <summary>Read each time a ToggleTabs renders, so it follows the user's preference.</summary>
  public Func<ToggleTitleFit> TitleFit { get; init; } = () => ToggleTitleFit.Shrink;

  /// <summary>Which VectorCanvas source forms are allowed. The default allows no network.</summary>
  public IVectorSourceResolver SourceResolver { get; init; } = VectorSourceResolver.CreateDefault();

  /// <summary>Off by default. On Android a selectable Text takes the tap, so turn it on only where no Text sits in a Button, CheckBox, Tabs header, Modal trigger, or ChoicePicker row.</summary>
  public bool IsTextSelectable { get; init; }
}

/// <summary>The CodeSoupCafe catalog: basic components drawn with library controls, and the mixable codesoupcafe.maui/1.0 catalog.</summary>
public static class CodeSoupCafeCatalog
{
  public const string CatalogId = "codesoupcafe.maui/1.0";

  /// <summary>Registers Text on MarkdownLabel, Icon on SvgIcon, Tabs on CardToggleView, and a themed Card in the basic catalog, then VectorCanvas, ToggleTabs, Calendar, Chip, Stepper, ProgressBar, Loading, Table, CardStrip, and the zoom functions in codesoupcafe.maui/1.0. Call it after AddBasicCatalog.</summary>
  public static IComponentAdapterRegistry UseCodeSoupCafeCatalog(this IComponentAdapterRegistry registry, FunctionRegistry functions, CodeSoupCafeCatalogOptions? options = null)
  {
    ArgumentNullException.ThrowIfNull(registry);
    ArgumentNullException.ThrowIfNull(functions);
    options ??= new CodeSoupCafeCatalogOptions();
    var canvases = new VectorCanvasViewRegistry();
    registry
      .Register(A2UIConstants.BasicCatalogId, new MarkdownTextAdapter(options.IsTextSelectable))
      .Register(A2UIConstants.BasicCatalogId, new SvgIconAdapter())
      .Register(A2UIConstants.BasicCatalogId, new CardToggleTabsAdapter())
      .Register(A2UIConstants.BasicCatalogId, new ThemedCardAdapter())
      .Register(CatalogId, new ToggleTabsAdapter(options.TitleFit))
      .Register(CatalogId, new VectorCanvasAdapter(options.SourceResolver, canvases))
      .Register(CatalogId, new CalendarAdapter())
      .Register(CatalogId, new ChipAdapter())
      .Register(CatalogId, new StepperAdapter())
      .Register(CatalogId, new ProgressBarAdapter())
      .Register(CatalogId, new LoadingAdapter())
      .Register(CatalogId, new TableAdapter())
      .Register(CatalogId, new CardStripAdapter());
    // A zoom changes only the view, so it is a viewing function.
    functions
      .Register(CatalogId, new ZoomToFitFunction(canvases), isViewing: true)
      .Register(CatalogId, new ZoomToElementFunction(canvases), isViewing: true)
      .Register(CatalogId, new ZoomToRectFunction(canvases), isViewing: true);
    return registry;
  }
}

/// <summary>Component and property names of the codesoupcafe.maui/1.0 catalog.</summary>
public static class LibraryComponent
{
  public const string VectorCanvas = "VectorCanvas";
  public const string ToggleTabs = "ToggleTabs";
  public const string Calendar = "Calendar";
  public const string Chip = "Chip";
  public const string Stepper = "Stepper";
  public const string ProgressBar = "ProgressBar";
  public const string Loading = "Loading";
  public const string Table = "Table";
  public const string CardStrip = "CardStrip";
}

public static class LibraryProperty
{
  public const string Source = "source";
  public const string Viewport = "viewport";
  public const string SelectedElementId = "selectedElementId";
  public const string Gestures = "gestures";
  public const string Minimap = "minimap";
  public const string MinScale = "minScale";
  public const string MaxScale = "maxScale";
  public const string Icon = "icon";
  public const string Scale = "scale";
  public const string CenterX = "centerX";
  public const string CenterY = "centerY";
  public const string Rotation = "rotation";
  public const string ElementId = "elementId";
  public const string PictureX = "pictureX";
  public const string PictureY = "pictureY";
  public const string SurfaceId = "surfaceId";
  public const string ComponentId = "componentId";
  public const string X = "x";
  public const string Y = "y";
  public const string Width = "width";
  public const string Height = "height";
  public const string Events = "events";
  public const string View = "view";
  public const string SelectedDate = "selectedDate";
  public const string ShownDate = "shownDate";
  public const string EventId = "eventId";
  public const string Date = "date";
  public const string Step = "step";
  public const string Active = "active";
  public const string Id = "id";
  public const string Title = "title";
  public const string Start = "start";
  public const string End = "end";
  public const string Color = "color";
  public const string Description = "description";
  public const string Theme = "theme";
  public const string Rows = "rows";
  public const string Items = "items";
  public const string Caption = "caption";
}

public static class LibraryTheme
{
  /// <summary>A canvas has no content height, so it gets one.</summary>
  public const double VectorCanvasHeight = 320;

  /// <summary>A month grid and its event list need room, so the calendar gets a height.</summary>
  public const double CalendarHeight = 480;

  /// <summary>A card in a sideways row needs a fixed width, so a long title wraps and cuts off inside it.</summary>
  public const double CardStripCardWidth = 220;
}
