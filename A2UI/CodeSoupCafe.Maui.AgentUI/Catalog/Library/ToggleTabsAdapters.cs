namespace CodeSoupCafe.Maui.AgentUI.Catalog.Library;

using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Catalogs;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.Controls;

/// <summary>One tab button: its title, and its icon markup when it has one.</summary>
public sealed record ToggleTab(string Title, string? IconSource);

/// <summary>ToggleTabs: a CardToggleView title row over the selected tab's child. Each tab may have an icon. The selection is view state, as in the basic Tabs.</summary>
public class ToggleTabsAdapter(Func<ToggleTitleFit> titleFit) : ComponentAdapter<ToggleTabsAdapter.ToggleTabsView>
{
  private const string ComponentDescription = "Tabs with a segmented title row. Each tab may have an icon; with an icon on every tab, a narrow view shows icons only.";
  private const string IconDescription = "An optional icon beside the tab title.";

  private static readonly Lazy<JsonObject> ToggleTabsSchema = new(BuildSchema);

  public override string ComponentName => LibraryComponent.ToggleTabs;

  public override JsonObject Schema => (JsonObject)ToggleTabsSchema.Value.DeepClone();

  protected override ToggleTabsView CreateView(ComponentContext context) => new();

  protected override void UpdateView(ToggleTabsView view, ComponentContext context)
  {
    var tabs = context.Node[BasicProperty.Tabs] as JsonArray ?? [];
    var buttons = new List<ToggleTab>(tabs.Count);
    var pages = new List<View>(tabs.Count);
    foreach (var tab in tabs.OfType<JsonObject>())
    {
      var icon = tab[LibraryProperty.Icon] is { } name ? IconSvg.FromIconName(context.Resolve(name), context) : null;
      buttons.Add(new ToggleTab(context.ResolveString(tab[BasicProperty.Title]) ?? string.Empty, icon));
      pages.Add(context.ChildOf(tab[BasicProperty.Child])?.View ?? PlaceholderView.Create());
    }

    view.Show(buttons, pages, titleFit());
  }

  // The basic Tabs definition plus an icon per tab, so the two never drift.
  private static JsonObject BuildSchema()
  {
    var schema = (JsonObject)BasicCatalogDocument.ComponentDefinition(BasicComponent.Tabs).DeepClone();
    schema["description"] = ComponentDescription;
    var properties = (JsonObject)schema["properties"]!;
    properties["component"] = new JsonObject { ["const"] = LibraryComponent.ToggleTabs };
    var icon = (JsonObject)BasicCatalogDocument.ComponentDefinition(BasicComponent.Icon)["properties"]![BasicProperty.Name]!.DeepClone();
    icon["description"] = IconDescription;
    var tabProperties = (JsonObject)properties[BasicProperty.Tabs]!["items"]!["properties"]!;
    tabProperties[LibraryProperty.Icon] = icon;
    return schema;
  }

  /// <summary>The title row and the selected page. Shrink needs an icon on every tab; otherwise the titles show and the row scrolls.</summary>
  public sealed class ToggleTabsView : VerticalStackLayout
  {
    private readonly ContentView header = new();
    private readonly ScrollView scrollHost = new() { Orientation = ScrollOrientation.Horizontal };
    private readonly Grid shrinkHost = new() { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)] };
    private readonly BoxView room = new() { Color = Colors.Transparent };
    private readonly ContentView body = new();
    private IReadOnlyList<View> pages = [];
    private IReadOnlyList<ToggleTab> shownTabs = [];
    private int selectedIndex;

    public ToggleTabsView()
    {
      Spacing = BasicTheme.Spacing;
      shrinkHost.Add(room, 1);
      Children.Add(header);
      Children.Add(body);
    }

    public CardToggleView Toggle { get; } = new() { HorizontalOptions = LayoutOptions.Start };

    public int SelectedIndex => selectedIndex;

    /// <summary>The fit in use, after the icon rule.</summary>
    public ToggleTitleFit? ShownFit { get; private set; }

    public void Show(IReadOnlyList<ToggleTab> tabs, IReadOnlyList<View> tabPages, ToggleTitleFit fit)
    {
      pages = tabPages;
      selectedIndex = Math.Clamp(selectedIndex, 0, Math.Max(0, pages.Count - 1));
      var shown = fit == ToggleTitleFit.Shrink && tabs.Count > 0 && tabs.All(tab => tab.IconSource is not null) ? ToggleTitleFit.Shrink : ToggleTitleFit.Scroll;
      if (shown != ShownFit)
      {
        PlaceToggle(shown);
      }

      if (!tabs.SequenceEqual(shownTabs))
      {
        BuildButtons(tabs);
      }

      Select(selectedIndex);
    }

    public void Select(int index)
    {
      selectedIndex = index;
      for (var position = 0; position < Toggle.Buttons.Count; position++)
      {
        Toggle.Buttons[position].IsOn = position == index;
      }

      ViewPlacement.SetContent(body, index < pages.Count ? pages[index] : null);
    }

    private void PlaceToggle(ToggleTitleFit fit)
    {
      ShownFit = fit;
      if (fit == ToggleTitleFit.Scroll)
      {
        shrinkHost.Remove(Toggle);
        Toggle.RoomView = null;
        Toggle.IsTextAlwaysShown = true;
        scrollHost.Content = Toggle;
        header.Content = scrollHost;
        return;
      }

      scrollHost.Content = null;
      Toggle.IsTextAlwaysShown = false;
      shrinkHost.Add(Toggle, 0);
      Toggle.RoomView = room;
      header.Content = shrinkHost;
    }

    // A tab with no icon gets no icon slot, so its title sits alone.
    private void BuildButtons(IReadOnlyList<ToggleTab> tabs)
    {
      shownTabs = tabs.ToArray();
      Toggle.Buttons.Clear();
      for (var position = 0; position < tabs.Count; position++)
      {
        var index = position;
        var tab = tabs[position];
        var button = new ToggleIconButton { Text = tab.Title, Source = tab.IconSource, Command = new Command(() => Select(index)) };
        if (tab.IconSource is null)
        {
          button.IconSize = 0;
        }

        SemanticProperties.SetDescription(button, tab.Title);
        Toggle.Buttons.Add(button);
      }

      Toggle.UpdateTextShown();
    }
  }
}

/// <summary>The basic Tabs on a CardToggleView title row. Basic tabs have no icons, so the titles always show and the row scrolls.</summary>
public sealed class CardToggleTabsAdapter() : ToggleTabsAdapter(() => ToggleTitleFit.Scroll)
{
  public override string ComponentName => BasicComponent.Tabs;

  public override JsonObject Schema => BasicCatalogDocument.ComponentDefinition(BasicComponent.Tabs);
}
