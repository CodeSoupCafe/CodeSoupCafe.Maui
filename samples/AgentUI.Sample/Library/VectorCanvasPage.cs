namespace AgentUI.Sample.Library;

using System.Globalization;
using AgentUI.Sample.Planner;
using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;
using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Drawing.Commands;
using CodeSoupCafe.Maui.Graphics.Vector;

/// <summary>A floor plan on VectorCanvasView: every gesture, the overlays, the corner minimap, a standalone minimap, the zoom commands, and an IDrawable source.</summary>
public sealed class VectorCanvasPage : ShowcasePage
{
  private const int GridStep = 20;
  private const int CrosshairSpan = 40;
  private const double MinimapHeight = 120;

  private string floorPlan = FloorPlanSvg;
  private readonly VectorCanvasView canvas;
  private readonly SelectionOverlay selectionOverlay = new();
  private readonly GridOverlay gridOverlay = new() { Spacing = GridStep * 5 };
  private readonly CrosshairOverlay crosshairOverlay = new();
  private readonly Label selection = new() { Text = SampleStrings.NothingSelected };
  private readonly Label viewport = new();
  private bool showsGrid;
  private bool showsCrosshair = true;
  private bool showsDrawable;
  private int roomIndex = -1;

  /// <summary>The floor plan in the theme on screen now, with one group per room id. The A2UI and AG-UI pages send it as data too.</summary>
  public static string FloorPlanSvg => Planner.FloorPlanSvg.Build(StarterHome.Rooms, Application.Current?.RequestedTheme == AppTheme.Dark);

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
    ThemePreference.Follow(this, ShowPlan);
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
    roomIndex = (roomIndex + 1) % StarterHome.Rooms.Count;
    var room = StarterHome.Rooms[roomIndex].Id;
    canvas.SelectedElementId = room;
    canvas.ZoomToElement(room);
  }

  private void ShowViewport()
  {
    var state = canvas.Viewport.State;
    viewport.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.ViewportFormat, state.Scale, state.CenterX, state.CenterY, state.Rotation);
  }

  private void ShowPlan(bool isDark)
  {
    floorPlan = Planner.FloorPlanSvg.Build(StarterHome.Rooms, isDark);
    if (!showsDrawable)
    {
      canvas.Source = floorPlan;
    }
  }

  private async void ShowDrawable(bool isOn)
  {
    showsDrawable = isOn;
    canvas.Source = null;
    if (!isOn)
    {
      canvas.Source = floorPlan;
      return;
    }

    canvas.Document = await new DrawableVectorSource(new BarChartDrawable(), new RectF(0, 0, 600, 400)).LoadAsync(CancellationToken.None);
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
