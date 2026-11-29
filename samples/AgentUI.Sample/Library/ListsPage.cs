namespace AgentUI.Sample.Library;

using System.Collections.ObjectModel;
using System.Globalization;
using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;
using CodeSoupCafe.Maui.Behaviors;
using CodeSoupCafe.Maui.Controls;
using ReactiveUI.Primitives;
using SkiaSharp;

/// <summary>A long list with ScrollSettleBehavior (settle phases and paging at the end), FastScrollBar (thumb and letter bubble), and a SnapshotCanvasView tile in every row.</summary>
public sealed class ListsPage : ShowcasePage
{
  private const int FirstPageSize = 300;
  private const int NextPageSize = 50;
  private const double RowHeight = 56;
  private const double TileWidth = 96;

  private static readonly string[] FirstNames = ["Ada", "Ben", "Cleo", "Dev", "Eli", "Fay", "Gus", "Hana", "Ivo", "Jun", "Kai", "Lena", "Milo", "Nia", "Omar", "Pia", "Quin", "Rosa", "Sam", "Tara", "Uma", "Vik", "Wren", "Xia", "Yuri", "Zoe"];
  private static readonly string[] LastNames = ["Abbott", "Brooks", "Chen", "Diaz", "Evans", "Fischer", "Garcia", "Hughes", "Ito", "Jones", "Khan", "Lopez"];

  private readonly ObservableCollection<PersonRow> rows = [];
  private readonly CollectionView list;
  private readonly FastScrollBar scrollBar = new() { HorizontalOptions = LayoutOptions.End };
  private readonly ScrollSettleBehavior settle = new();
  private readonly Label status = new();
  private IDisposable? phaseSubscription;
  private int nextSeed;

  public ListsPage()
    : base(SampleStrings.ListsPageTitle)
  {
    AddPage(FirstPageSize, sorted: true);
    list = new CollectionView { ItemsSource = rows, ItemTemplate = new DataTemplate(CreateRow) };
    settle.LoadOlderCommand = new Command(() => AddPage(NextPageSize, sorted: false));
    list.Behaviors.Add(settle);
    list.Scrolled += OnScrolled;
    scrollBar.DragMoved += (_, fraction) => ScrollToFraction(fraction);
    scrollBar.DragCompleted += (_, fraction) => ScrollToFraction(fraction);
    status.Text = SampleStrings.ListIdle;

    var host = new Grid();
    host.Add(list);
    host.Add(scrollBar);

    var layout = new Grid { Padding = 12, RowSpacing = 8, RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)] };
    layout.Add(new Label { Text = SampleStrings.ListsDescription, FontSize = 13 }, 0, 0);
    layout.Add(status, 0, 1);
    layout.Add(host, 0, 2);
    SetBody(layout);
  }

  protected override void OnAppearing()
  {
    base.OnAppearing();
    phaseSubscription ??= settle.Phases.Subscribe(phase => status.Text = string.Format(
      CultureInfo.CurrentCulture, SampleStrings.ListPhaseFormat, phase, settle.SettledRange.FirstIndex, settle.SettledRange.LastIndex, rows.Count));
  }

  protected override void OnDisappearing()
  {
    phaseSubscription?.Dispose();
    phaseSubscription = null;
    base.OnDisappearing();
  }

  private static View CreateRow()
  {
    var name = new Label { VerticalOptions = LayoutOptions.Center };
    name.SetBinding(Label.TextProperty, new Binding(nameof(PersonRow.Name)));
    var grid = new Grid { HeightRequest = RowHeight, Padding = new Thickness(12, 4, 36, 4), ColumnSpacing = 12, ColumnDefinitions = [new ColumnDefinition(TileWidth), new ColumnDefinition(GridLength.Star)] };
    grid.Add(new SparklineTile(), 0);
    grid.Add(name, 1);
    return grid;
  }

  // The first page is sorted, so the bubble letters run A to Z; later pages arrive as a feed would.
  private void AddPage(int count, bool sorted)
  {
    var page = Enumerable.Range(nextSeed, count).Select(seed => new PersonRow($"{FirstNames[seed % FirstNames.Length]} {LastNames[(seed / FirstNames.Length) % LastNames.Length]}", seed)).ToList();
    nextSeed += count;
    foreach (var row in sorted ? page.OrderBy(row => row.Name, StringComparer.CurrentCulture) : page.AsEnumerable())
    {
      rows.Add(row);
    }
  }

  private void OnScrolled(object? sender, ItemsViewScrolledEventArgs e)
  {
    if (scrollBar.IsDragging || rows.Count == 0)
    {
      return;
    }

    var visible = Math.Max(1, e.LastVisibleItemIndex - e.FirstVisibleItemIndex);
    var fraction = e.FirstVisibleItemIndex / (double)Math.Max(1, rows.Count - visible);
    scrollBar.ShowAt(Math.Clamp(fraction, 0, 1));
    scrollBar.SetBubbleText(rows[Math.Clamp(e.FirstVisibleItemIndex, 0, rows.Count - 1)].Name[..1]);
    scrollBar.HideSoon();
  }

  private void ScrollToFraction(double fraction)
  {
    if (rows.Count == 0)
    {
      return;
    }

    var index = (int)Math.Round(fraction * (rows.Count - 1));
    scrollBar.SetBubbleText(rows[index].Name[..1]);
    list.ScrollTo(index, position: ScrollToPosition.Start, animate: false);
  }

  /// <summary>One list row. The seed draws the row's sparkline.</summary>
  public sealed record PersonRow(string Name, int Seed);

  /// <summary>Draws the row's sparkline once into a snapshot. Inside the settle gate it waits until the list stops.</summary>
  private sealed class SparklineTile : SnapshotCanvasView
  {
    private const int PointCount = 12;

    protected override bool DrawContent(SKCanvas canvas, SKImageInfo info)
    {
      if (BindingContext is not PersonRow row)
      {
        return false;
      }

      var random = new Random(row.Seed);
      var points = Enumerable.Range(0, PointCount)
        .Select(index => new SKPoint(info.Width * index / (float)(PointCount - 1), info.Height * (0.15f + (0.7f * (float)random.NextDouble()))))
        .ToArray();
      canvas.Clear(SKColors.Transparent);
      using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, StrokeCap = SKStrokeCap.Round, Color = SKColor.FromHsl(row.Seed * 37 % 360, 60, 45) };
      canvas.DrawPoints(SKPointMode.Polygon, points, paint);
      return true;
    }
  }
}
