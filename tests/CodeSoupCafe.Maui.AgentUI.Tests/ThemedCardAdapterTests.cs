using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Catalog;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace CodeSoupCafe.Maui.AgentUI.Tests;

/// <summary>Spec 355: the themed Card and the Table part.</summary>
public class ThemedCardAdapterTests
{
  private const string CreateSurface = """{"version": "1.0", "createSurface": {"surfaceId": "s"}}""";
  private const string LibraryCatalog = "\"@catalogId\": \"codesoupcafe.maui/1.0\"";

  [Fact]
  public async Task Table_ShowsTheThemeHeaderTitleAndEveryRow()
  {
    await using var host = new Host();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components($$$"""
      [{"id": "root", "component": "Table", {{{LibraryCatalog}}}, "theme": "ticket", "title": "Dune: Part Three",
        "rows": [["Theater", "AMC 12"], ["Seat", "H7"], ["Time", "7:30 PM"]]}]
      """));
    using var renderer = host.Render();

    var table = renderer.RootView.Should().BeOfType<TableAdapter.TableView>().Subject;

    table.Header.IsVisible.Should().BeTrue();
    table.Header.ShownTheme!.Name.Should().Be("ticket");
    table.Header.Title.Text.Should().Be("Dune: Part Three");
    table.Header.Glyph.Source.Should().Contain("viewBox=\"0 -960 960 960\"");
    table.ShownRowCount.Should().Be(3);
    table.Cells.Select(cell => cell.Text).Should().Equal("Theater", "AMC 12", "Seat", "H7", "Time", "7:30 PM");
    host.Errors.Should().BeEmpty();
  }

  [Fact]
  public async Task Table_HasNoColumnTitles_AndAStrayColumnsListIsIgnored()
  {
    await using var host = new Host();
    await host.ApplyAsync(CreateSurface);
    // The columns list is the placeholder a small model wrote when the property existed; it must not become a row.
    await host.ApplyAsync(Components($$$"""
      [{"id": "root", "component": "Table", {{{LibraryCatalog}}}, "theme": "score", "columns": ["text", "text"], "rows": [["Home", "3"], ["Away", "1"]]}]
      """));
    using var renderer = host.Render();

    var table = (TableAdapter.TableView)renderer.RootView!;

    new TableAdapter().Schema["properties"]!.AsObject().Should().NotContainKey("columns");
    table.Cells.Select(cell => cell.Text).Should().Equal("Home", "3", "Away", "1");
    table.ShownRowCount.Should().Be(2);
    host.Errors.Should().BeEmpty();
  }

  [Fact]
  public async Task Table_WithAThemeAndNoTitle_ShowsTheHeaderWithNoTitleLabel()
  {
    await using var host = new Host();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components($$$"""[{"id": "root", "component": "Table", {{{LibraryCatalog}}}, "theme": "score", "rows": [["Home", "3"]]}]"""));
    using var renderer = host.Render();

    var table = (TableAdapter.TableView)renderer.RootView!;
    table.Header.IsVisible.Should().BeTrue();
    table.Header.ShownTheme!.Name.Should().Be("score");
    table.Header.Title.IsVisible.Should().BeFalse();
  }

  [Fact]
  public async Task Table_WithATitleAndNoTheme_UsesTheInfoTheme()
  {
    await using var host = new Host();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components($$$"""[{"id": "root", "component": "Table", {{{LibraryCatalog}}}, "title": "Crew", "rows": [["Name", "Ada"]]}]"""));
    using var renderer = host.Render();

    var table = (TableAdapter.TableView)renderer.RootView!;
    table.Header.IsVisible.Should().BeTrue();
    table.Header.ShownTheme!.Name.Should().Be(CardThemeCatalog.DefaultName);
    table.Header.Title.Text.Should().Be("Crew");
  }

  [Fact]
  public async Task Table_WithNoThemeAndNoTitle_HidesTheHeader_AndKeepsTheRows()
  {
    await using var host = new Host();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components($$$"""[{"id": "root", "component": "Table", {{{LibraryCatalog}}}, "rows": [["Name", "Ada"]]}]"""));
    using var renderer = host.Render();

    var table = (TableAdapter.TableView)renderer.RootView!;
    table.Header.IsVisible.Should().BeFalse();
    table.Cells.Select(cell => cell.Text).Should().Equal("Name", "Ada");
    host.Errors.Should().BeEmpty();
  }

  [Fact]
  public async Task Table_RowsBoundToTheDataModel_FollowAnUpdate()
  {
    await using var host = new Host();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/rows", """[["Steps", "4200"]]"""));
    await host.ApplyAsync(Components($$$"""[{"id": "root", "component": "Table", {{{LibraryCatalog}}}, "theme": "health", "rows": {"@path": "/rows"}}]"""));
    using var renderer = host.Render();

    await host.ApplyAsync(Model("/rows", """[["Steps", "5100"], ["Sleep", "7.5"]]"""));

    var table = (TableAdapter.TableView)renderer.RootView!;
    table.ShownRowCount.Should().Be(2);
    table.Cells.Select(cell => cell.Text).Should().Equal("Steps", "5100", "Sleep", "7.5");
  }

  [Fact]
  public async Task Table_UnknownTheme_ReportsAnError_AndShowsNoHeader()
  {
    await using var host = new Host();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components($$$"""[{"id": "root", "component": "Table", {{{LibraryCatalog}}}, "theme": "movie", "rows": [["Seat", "H7"]]}]"""));
    using var renderer = host.Render();

    ((TableAdapter.TableView)renderer.RootView!).Header.IsVisible.Should().BeFalse();
    host.Errors.Select(error => error.Error!.Code).Should().Equal(A2UIErrorCodes.ValidationFailed);
  }

  [Fact]
  public async Task Table_ABoundTheme_ReportsAnError_AndTheRowsKeepTheInfoAccent()
  {
    await using var host = new Host();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Model("/look", "\"ticket\""));
    await host.ApplyAsync(Components($$$"""[{"id": "root", "component": "Table", {{{LibraryCatalog}}}, "theme": {"@path": "/look"}, "rows": [["Seat", "H7"]]}]"""));
    using var renderer = host.Render();

    var table = (TableAdapter.TableView)renderer.RootView!;
    table.Header.IsVisible.Should().BeFalse();
    table.Cells.Should().HaveCount(2);
    host.Errors.Select(error => error.Error!.Code).Should().Equal(A2UIErrorCodes.ValidationFailed);
  }

  [Fact]
  public async Task Table_ARowThatIsNotAList_IsSkippedAndReported()
  {
    await using var host = new Host();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components($$$"""[{"id": "root", "component": "Table", {{{LibraryCatalog}}}, "rows": [["Seat", "H7"], "Row J"]}]"""));
    using var renderer = host.Render();

    ((TableAdapter.TableView)renderer.RootView!).ShownRowCount.Should().Be(1);
    host.Errors.Select(error => error.Error!.Code).Should().Equal(A2UIErrorCodes.ValidationFailed);
  }

  [Fact]
  public async Task Card_WithAThemeAndTitle_ShowsTheHeaderOverItsChildren()
  {
    await using var host = new Host();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""
      [{"id": "root", "component": "Card", "theme": "receipt", "title": "Order 1042", "children": ["note", "total"]},
       {"id": "note", "component": "Text", "text": "Paid"}, {"id": "total", "component": "Text", "text": "$12"}]
      """));
    using var renderer = host.Render();

    var card = renderer.RootView.Should().BeOfType<ThemedCardView>().Subject;

    card.Header.IsVisible.Should().BeTrue();
    card.Header.ShownTheme!.Name.Should().Be("receipt");
    card.Header.Title.Text.Should().Be("Order 1042");
    ((VerticalStackLayout)card.Body.Content).Children.Should().Equal(renderer.RenderedViews["note"], renderer.RenderedViews["total"]);
  }

  [Fact]
  public async Task Card_WithNoThemeOrTitle_LooksLikeAPlainCard()
  {
    await using var host = new Host();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""
      [{"id": "root", "component": "Card", "children": ["note"]}, {"id": "note", "component": "Text", "text": "Paid"}]
      """));
    using var renderer = host.Render();

    var card = (ThemedCardView)renderer.RootView!;

    card.Header.IsVisible.Should().BeFalse();
    ((VerticalStackLayout)card.Body.Content).Children.Should().Equal(renderer.RenderedViews["note"]);
  }

  [Fact]
  public async Task Card_WithOnlyATitle_UsesTheInfoTheme()
  {
    await using var host = new Host();
    await host.ApplyAsync(CreateSurface);
    await host.ApplyAsync(Components("""
      [{"id": "root", "component": "Card", "title": "Note", "children": ["note"]}, {"id": "note", "component": "Text", "text": "Paid"}]
      """));
    using var renderer = host.Render();

    ((ThemedCardView)renderer.RootView!).Header.ShownTheme!.Name.Should().Be(CardThemeCatalog.DefaultName);
  }

  [Fact]
  public void Schemas_TableNeedsOnlyRows_AndTheThemeListsEveryName()
  {
    var table = new TableAdapter().Schema;
    var card = new ThemedCardAdapter().Schema;

    table["required"]!.AsArray().Select(item => item!.GetValue<string>()).Should().Equal("component", "rows");
    table["properties"]!["theme"]!["enum"]!.AsArray().Select(item => item!.GetValue<string>()).Should().Equal(CardThemeCatalog.Names);
    card["properties"]!["theme"]!["enum"]!.AsArray().Should().HaveCount(CardThemeCatalog.Names.Count);
    card["required"]!.AsArray().Select(item => item!.GetValue<string>()).Should().Equal("component", "children");
    card["properties"]!.AsObject().ContainsKey("child").Should().BeFalse("the card lists its children");
  }

  [Fact]
  public void EveryTheme_HasAGlyphThatDraws()
  {
    foreach (var theme in CardThemeCatalog.ByName.Values)
    {
      IconSvg.FromSvgPath(theme.GlyphPath).Should().NotBeNull(theme.Name);
    }
  }

  private static string Components(string componentsJson) =>
    $$$"""{"version": "1.0", "updateComponents": {"surfaceId": "s", "components": {{{componentsJson}}}}}""";

  private static string Model(string path, string valueJson) =>
    $$$"""{"version": "1.0", "updateDataModel": {"surfaceId": "s", "path": "{{{path}}}", "value": {{{valueJson}}}}}""";

  private sealed class Host : IAsyncDisposable
  {
    private readonly object sync = new();
    private readonly List<RendererToAgentEnvelope> sent = [];

    public Host()
    {
      var functions = FunctionRegistry.CreateBasic();
      var registry = new ComponentAdapterRegistry().AddBasicCatalog().UseCodeSoupCafeCatalog(functions);
      Processor = new A2UIProcessor(functions);
      Session = new A2UISession(Processor, registry);
      Session.MessageSent += (_, message) =>
      {
        lock (sync)
        {
          sent.Add(message);
        }
      };
    }

    public A2UIProcessor Processor { get; }

    public A2UISession Session { get; }

    public IReadOnlyList<RendererToAgentEnvelope> Errors
    {
      get
      {
        lock (sync)
        {
          return [.. sent.Where(message => message.Error is not null)];
        }
      }
    }

    public Task ApplyAsync(string json) => Session.ApplyAsync(AgentToRendererEnvelope.Parse(json));

    public SurfaceRenderer Render() => new(Session, Processor.Surfaces.TryGet("s", out var surface) ? surface : throw new InvalidOperationException("No surface yet."), null, NullLogger.Instance);

    public ValueTask DisposeAsync() => Session.DisposeAsync();
  }
}
