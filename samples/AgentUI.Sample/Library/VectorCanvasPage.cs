namespace AgentUI.Sample.Library;

using System.Globalization;
using System.Text;
using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;
using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Drawing.Commands;
using CodeSoupCafe.Maui.Graphics.Vector;

/// <summary>A floor plan on VectorCanvasView: every gesture, the overlays, the corner minimap, a standalone minimap, the zoom commands, and an IDrawable source.</summary>
public sealed class VectorCanvasPage : ShowcasePage
{
  private const int GridStep = 20;
  private const int PlanWidth = 1200;
  private const int PlanHeight = 800;
  private const int CrosshairSpan = 40;
  private const double MinimapHeight = 120;

  private static readonly (string Id, int X, int Y, int Width, int Height, string Fill)[] Rooms =
  [
    ("kitchen", 40, 40, 360, 300, "#FFE0B2"),
    ("living_room", 420, 40, 520, 420, "#C8E6C9"),
    ("bedroom", 960, 40, 200, 360, "#BBDEFB"),
    ("bath", 40, 360, 200, 200, "#E1BEE7"),
    ("office", 260, 480, 420, 280, "#FFF9C4"),
    ("garage", 700, 480, 460, 280, "#CFD8DC"),
  ];

  private readonly string floorPlan = FloorPlanSvg;
  private readonly VectorCanvasView canvas;
  private readonly SelectionOverlay selectionOverlay = new();
  private readonly GridOverlay gridOverlay = new() { Spacing = GridStep * 5 };
  private readonly CrosshairOverlay crosshairOverlay = new();
  private readonly Label selection = new() { Text = SampleStrings.NothingSelected };
  private readonly Label viewport = new();
  private bool showsGrid;
  private bool showsCrosshair = true;
  private int roomIndex = -1;

  /// <summary>The floor plan, with one group per room id. The A2UI catalog page sends it as data too.</summary>
  public static string FloorPlanSvg { get; } = BuildFloorPlan();

  public VectorCanvasPage()
    : base(SampleStrings.CanvasTabTitle)
  {
    canvas = new VectorCanvasView { Source = floorPlan, ShowMinimap = true };
    ApplyOverlays();
    canvas.ElementTapped += (_, e) =>
    {
      crosshairOverlay.Crosshair = new SetCrossHairCommand(e.PicturePoint, CrosshairSpan, CrosshairSpan);
    };
    canvas.PropertyChanged += (_, e) =>
    {
      if (e.PropertyName == nameof(VectorCanvasView.SelectedElementId))
      {
        selection.Text = canvas.SelectedElementId is { } id
          ? string.Format(CultureInfo.CurrentCulture, SampleStrings.SelectedElementFormat, id)
          : SampleStrings.NothingSelected;
      }
    };
    canvas.ViewportChanged += (_, _) => ShowViewport();

    var minimap = new VectorMinimapView { HeightRequest = MinimapHeight };
    minimap.SetBinding(VectorMinimapView.DocumentProperty, new Binding(nameof(VectorCanvasView.Document), source: canvas));
    minimap.SetBinding(VectorMinimapView.ViewportProperty, new Binding(nameof(VectorCanvasView.Viewport), source: canvas));

    var tools = Wrap(
      Action(SampleStrings.ZoomToFitButton, canvas.ZoomToFit),
      Action(SampleStrings.ResetButton, canvas.Reset),
      Action(SampleStrings.NextRoomButton, ZoomToNextRoom),
      Action(SampleStrings.MoveMinimapButton, () => canvas.MinimapCorner = (VectorMinimapCorner)(((int)canvas.MinimapCorner + 1) % 4)),
      Toggle(SampleStrings.CornerMinimapToggle, true, isOn => canvas.ShowMinimap = isOn),
      Toggle(SampleStrings.GridToggle, false, isOn => { showsGrid = isOn; ApplyOverlays(); }),
      Toggle(SampleStrings.CrosshairToggle, true, isOn => { showsCrosshair = isOn; ApplyOverlays(); }),
      Toggle(SampleStrings.RotationToggle, false, isOn => canvas.Gestures = isOn ? GesturesWithRotation() : null),
      Toggle(SampleStrings.DrawableToggle, false, ShowDrawable));

    var footer = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 12 };
    footer.Add(new VerticalStackLayout { Spacing = 4, Children = { selection, viewport, new Label { Text = SampleStrings.StandaloneMinimapCaption, FontSize = 12 } } }, 0);
    footer.Add(minimap, 1);

    var layout = new Grid
    {
      Padding = 12,
      RowSpacing = 8,
      RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto)],
    };
    layout.Add(tools, 0, 0);
    layout.Add(canvas, 0, 1);
    layout.Add(footer, 0, 2);
    SetBody(layout);
  }

  // RotateGesture takes the place of PinchZoomGesture; the order is the default chain's order.
  private static IReadOnlyList<IVectorGesture> GesturesWithRotation() =>
    [new RotateGesture(), new TapZoomGesture(), new PanGesture(), new DoubleTapZoomGesture(), new WheelZoomGesture(), new TapSelectGesture()];

  private void ApplyOverlays()
  {
    var overlays = new List<IVectorOverlay>();
    if (showsGrid)
    {
      overlays.Add(gridOverlay);
    }

    overlays.Add(selectionOverlay);
    if (showsCrosshair)
    {
      overlays.Add(crosshairOverlay);
    }

    canvas.Overlays = overlays;
  }

  private void ZoomToNextRoom()
  {
    roomIndex = (roomIndex + 1) % Rooms.Length;
    var room = Rooms[roomIndex].Id;
    canvas.SelectedElementId = room;
    canvas.ZoomToElement(room);
  }

  private void ShowViewport()
  {
    var state = canvas.Viewport.State;
    viewport.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.ViewportFormat, state.Scale, state.CenterX, state.CenterY, state.Rotation);
  }

  private async void ShowDrawable(bool isOn)
  {
    canvas.Source = null;
    if (!isOn)
    {
      canvas.Source = floorPlan;
      return;
    }

    canvas.Document = await new DrawableVectorSource(new BarChartDrawable(), new RectF(0, 0, 600, 400)).LoadAsync(CancellationToken.None);
  }

  // Many grid lines give the picture enough paths to show that it stays sharp at every scale.
  private static string BuildFloorPlan()
  {
    var svg = new StringBuilder();
    svg.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {PlanWidth} {PlanHeight}\">");
    svg.Append(CultureInfo.InvariantCulture, $"<rect x=\"0\" y=\"0\" width=\"{PlanWidth}\" height=\"{PlanHeight}\" fill=\"#FAFAFA\"/>");
    for (var x = 0; x <= PlanWidth; x += GridStep)
    {
      svg.Append(CultureInfo.InvariantCulture, $"<line x1=\"{x}\" y1=\"0\" x2=\"{x}\" y2=\"{PlanHeight}\" stroke=\"#E0E0E0\" stroke-width=\"0.5\"/>");
    }

    for (var y = 0; y <= PlanHeight; y += GridStep)
    {
      svg.Append(CultureInfo.InvariantCulture, $"<line x1=\"0\" y1=\"{y}\" x2=\"{PlanWidth}\" y2=\"{y}\" stroke=\"#E0E0E0\" stroke-width=\"0.5\"/>");
    }

    foreach (var room in Rooms)
    {
      svg.Append(CultureInfo.InvariantCulture, $"<g id=\"{room.Id}\"><rect x=\"{room.X}\" y=\"{room.Y}\" width=\"{room.Width}\" height=\"{room.Height}\" fill=\"{room.Fill}\" stroke=\"#455A64\" stroke-width=\"4\"/>");
      svg.Append(CultureInfo.InvariantCulture, $"<text x=\"{room.X + 16}\" y=\"{room.Y + 36}\" font-family=\"sans-serif\" font-size=\"24\" fill=\"#263238\">{room.Id}</text></g>");
    }

    svg.Append("</svg>");
    return svg.ToString();
  }

  /// <summary>A MAUI IDrawable chart. DrawableVectorSource records it once, so the canvas zooms it with no change to its drawing code.</summary>
  private sealed class BarChartDrawable : IDrawable
  {
    private static readonly float[] Values = [0.35f, 0.6f, 0.8f, 0.45f, 0.9f, 0.7f, 0.55f, 0.3f];

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
      canvas.FillColor = Colors.White;
      canvas.FillRectangle(dirtyRect);
      var barWidth = dirtyRect.Width / ((Values.Length * 2) + 1);
      for (var index = 0; index < Values.Length; index++)
      {
        var height = Values[index] * (dirtyRect.Height - 40);
        canvas.FillColor = Color.FromHsla(index / (double)Values.Length, 0.55, 0.55);
        canvas.FillRectangle(barWidth * ((index * 2) + 1), dirtyRect.Bottom - 20 - height, barWidth, height);
      }

      canvas.StrokeColor = Colors.Gray;
      canvas.StrokeSize = 2;
      canvas.DrawLine(10, dirtyRect.Bottom - 20, dirtyRect.Right - 10, dirtyRect.Bottom - 20);
    }
  }
}
