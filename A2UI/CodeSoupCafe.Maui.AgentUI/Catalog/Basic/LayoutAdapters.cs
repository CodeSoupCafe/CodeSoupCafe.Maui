namespace CodeSoupCafe.Maui.AgentUI.Catalog.Basic;

using System.Text.Json.Nodes;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;

/// <summary>Moves rendered child views into place. A view has one parent, so it leaves its old parent first.</summary>
public static class ViewPlacement
{
  /// <summary>Sets the children of a layout. Nothing changes when the views are already there in order.</summary>
  public static void SetChildren(Layout layout, IReadOnlyList<View> views)
  {
    if (layout.Children.Count == views.Count && layout.Children.Zip(views).All(pair => ReferenceEquals(pair.First, pair.Second)))
    {
      return;
    }

    layout.Children.Clear();
    foreach (var view in views)
    {
      Detach(view);
      layout.Children.Add(view);
    }
  }

  public static void SetContent(ContentView host, View? view)
  {
    if (!ReferenceEquals(host.Content, view))
    {
      Detach(view);
      host.Content = view;
    }
  }

  public static void SetContent(Border host, View? view)
  {
    if (!ReferenceEquals(host.Content, view))
    {
      Detach(view);
      host.Content = view;
    }
  }

  public static void SetContent(ScrollView host, View? view)
  {
    if (!ReferenceEquals(host.Content, view))
    {
      Detach(view);
      host.Content = view;
    }
  }

  public static void Detach(View? view)
  {
    switch (view?.Parent)
    {
      case Layout layout:
        layout.Children.Remove(view);
        break;
      case ContentView content:
        content.Content = null;
        break;
      case Border border:
        border.Content = null;
        break;
      case ScrollView scroll:
        scroll.Content = null;
        break;
    }
  }
}

/// <summary>Row and Column on a FlexLayout, so justify, align, and weight (flex-grow) map one to one.</summary>
public abstract class FlexAdapter(FlexDirection direction) : ComponentAdapter<FlexAdapter.FlexView>
{
  private const string DefaultJustify = "start";

  private static readonly IReadOnlyDictionary<string, FlexJustify> Justifications = new Dictionary<string, FlexJustify>(StringComparer.Ordinal)
  {
    ["start"] = FlexJustify.Start,
    ["center"] = FlexJustify.Center,
    ["end"] = FlexJustify.End,
    ["spaceBetween"] = FlexJustify.SpaceBetween,
    ["spaceAround"] = FlexJustify.SpaceAround,
    ["spaceEvenly"] = FlexJustify.SpaceEvenly,
    ["stretch"] = FlexJustify.Start,
  };

  private static readonly IReadOnlyDictionary<string, FlexAlignItems> Alignments = new Dictionary<string, FlexAlignItems>(StringComparer.Ordinal)
  {
    ["start"] = FlexAlignItems.Start,
    ["center"] = FlexAlignItems.Center,
    ["end"] = FlexAlignItems.End,
    ["stretch"] = FlexAlignItems.Stretch,
  };

  protected override FlexView CreateView(ComponentContext context) => new(new FlexLayout { Direction = direction, Wrap = FlexWrap.NoWrap });

  protected override void UpdateView(FlexView host, ComponentContext context)
  {
    var view = host.Flex;
    var justify = context.Literal(BasicProperty.Justify) ?? DefaultJustify;
    view.JustifyContent = Justifications.GetValueOrDefault(justify, FlexJustify.Start);
    view.AlignItems = Alignments.GetValueOrDefault(context.Literal(BasicProperty.Align) ?? BasicValue.Stretch, FlexAlignItems.Stretch);
    var children = context.Children(BasicProperty.Children);
    for (var index = 0; index < children.Count; index++)
    {
      var child = children[index];
      var grow = (float)(child.Weight ?? (justify == BasicValue.Stretch ? 1 : 0));
      FlexLayout.SetGrow(child.View, grow);

      // In a Row a weighted child starts at zero (CSS flex: N), so the width splits by weight; a Column keeps content height, since MAUI has no min-content floor.
      FlexLayout.SetBasis(child.View, grow > 0 && direction == FlexDirection.Row ? new FlexBasis(0) : FlexBasis.Auto);
      child.View.Margin = index == 0 ? default : direction == FlexDirection.Row ? new Thickness(BasicTheme.Spacing, 0, 0, 0) : new Thickness(0, BasicTheme.Spacing, 0, 0);
    }

    ViewPlacement.SetChildren(view, children.Select(child => child.View).ToArray());
  }

  /// <summary>Hosts the FlexLayout. MAUI merges a FlexLayout child into its parent's flex tree and collapses it, so a Row or Column is never a direct flex child.</summary>
  public sealed class FlexView : ContentView
  {
    public FlexView(FlexLayout flex)
    {
      Flex = flex;
      Content = flex;
    }

    public FlexLayout Flex { get; }
  }
}

public sealed class RowAdapter() : FlexAdapter(FlexDirection.Row)
{
  public override string ComponentName => BasicComponent.Row;
}

public sealed class ColumnAdapter() : FlexAdapter(FlexDirection.Column)
{
  public override string ComponentName => BasicComponent.Column;
}

/// <summary>A scrolling list, vertical or horizontal.</summary>
public sealed class ListAdapter : ComponentAdapter<ScrollView>
{
  private static readonly IReadOnlyDictionary<string, LayoutOptions> Alignments = new Dictionary<string, LayoutOptions>(StringComparer.Ordinal)
  {
    ["start"] = LayoutOptions.Start,
    ["center"] = LayoutOptions.Center,
    ["end"] = LayoutOptions.End,
    ["stretch"] = LayoutOptions.Fill,
  };

  public override string ComponentName => BasicComponent.List;

  protected override ScrollView CreateView(ComponentContext context) => new() { Content = new StackLayout { Spacing = BasicTheme.Spacing } };

  protected override void UpdateView(ScrollView view, ComponentContext context)
  {
    var isHorizontal = context.Literal(BasicProperty.Direction) == BasicValue.Horizontal;
    var stack = (StackLayout)view.Content;
    view.Orientation = isHorizontal ? ScrollOrientation.Horizontal : ScrollOrientation.Vertical;
    stack.Orientation = isHorizontal ? StackOrientation.Horizontal : StackOrientation.Vertical;
    var alignment = Alignments.GetValueOrDefault(context.Literal(BasicProperty.Align) ?? BasicValue.Stretch, LayoutOptions.Fill);
    var children = context.Children(BasicProperty.Children);
    foreach (var child in children)
    {
      if (isHorizontal)
      {
        child.View.VerticalOptions = alignment;
      }
      else
      {
        child.View.HorizontalOptions = alignment;
      }
    }

    ViewPlacement.SetChildren(stack, children.Select(child => child.View).ToArray());
  }
}

/// <summary>A rounded, outlined container for one child.</summary>
public sealed class CardAdapter : ComponentAdapter<Border>
{
  public override string ComponentName => BasicComponent.Card;

  protected override Border CreateView(ComponentContext context)
  {
    var card = new Border
    {
      Padding = BasicTheme.CardPadding,
      StrokeThickness = 1,
      StrokeShape = new RoundRectangle { CornerRadius = BasicTheme.CardCornerRadius },
    };
    card.SetAppThemeColor(VisualElement.BackgroundColorProperty, BasicTheme.CardLight, BasicTheme.CardDark);
    card.SetAppTheme<Brush>(Border.StrokeProperty, new SolidColorBrush(BasicTheme.OutlineLight), new SolidColorBrush(BasicTheme.OutlineDark));
    return card;
  }

  protected override void UpdateView(Border view, ComponentContext context) => ViewPlacement.SetContent(view, context.Child(BasicProperty.Child)?.View);
}

/// <summary>Tab titles over the selected tab's child. The selection is view state; it does not go to the data model.</summary>
public sealed class TabsAdapter : ComponentAdapter<TabsAdapter.TabsView>
{
  public override string ComponentName => BasicComponent.Tabs;

  protected override TabsView CreateView(ComponentContext context) => new();

  protected override void UpdateView(TabsView view, ComponentContext context)
  {
    var tabs = context.Node[BasicProperty.Tabs] as JsonArray ?? [];
    var titles = new List<string>(tabs.Count);
    var pages = new List<View>(tabs.Count);
    foreach (var tab in tabs.OfType<JsonObject>())
    {
      titles.Add(context.ResolveString(tab[BasicProperty.Title]) ?? string.Empty);
      pages.Add(context.ChildOf(tab[BasicProperty.Child])?.View ?? PlaceholderView.Create());
    }

    view.Show(titles, pages);
  }

  public sealed class TabsView : VerticalStackLayout
  {
    private readonly HorizontalStackLayout header = new() { Spacing = BasicTheme.CardPadding };
    private readonly ContentView body = new();
    private IReadOnlyList<View> pages = [];
    private int selectedIndex;

    public TabsView()
    {
      Spacing = BasicTheme.Spacing;
      Children.Add(new ScrollView { Orientation = ScrollOrientation.Horizontal, Content = header });
      Children.Add(body);
    }

    public int SelectedIndex => selectedIndex;

    public void Show(IReadOnlyList<string> titles, IReadOnlyList<View> tabPages)
    {
      pages = tabPages;
      selectedIndex = Math.Clamp(selectedIndex, 0, Math.Max(0, pages.Count - 1));
      header.Children.Clear();
      for (var index = 0; index < titles.Count; index++)
      {
        header.Children.Add(CreateTitle(titles[index], index));
      }

      Select(selectedIndex);
    }

    public void Select(int index)
    {
      selectedIndex = index;
      for (var position = 0; position < header.Children.Count; position++)
      {
        var title = (Label)header.Children[position];
        var isSelected = position == index;
        title.FontAttributes = isSelected ? FontAttributes.Bold : FontAttributes.None;
        if (isSelected)
        {
          title.SetAppThemeColor(Label.TextColorProperty, BasicTheme.PrimaryLight, BasicTheme.PrimaryDark);
        }
        else
        {
          title.SetAppThemeColor(Label.TextColorProperty, BasicTheme.MutedLight, BasicTheme.MutedDark);
        }
      }

      ViewPlacement.SetContent(body, index < pages.Count ? pages[index] : null);
    }

    private Label CreateTitle(string text, int index)
    {
      var title = new Label { Text = text, Padding = new Thickness(0, BasicTheme.Spacing) };
      var tap = new TapGestureRecognizer();
      tap.Tapped += (_, _) => Select(index);
      title.GestureRecognizers.Add(tap);
      return title;
    }
  }
}

/// <summary>The trigger opens the content in a CommunityToolkit popup on the page, so a small card never clips it.</summary>
public sealed class ModalAdapter : ComponentAdapter<ModalAdapter.ModalView>
{
  public override string ComponentName => BasicComponent.Modal;

  protected override ModalView CreateView(ComponentContext context) => new(context.Logger);

  protected override void UpdateView(ModalView view, ComponentContext context)
  {
    view.SetTrigger(context.Child(BasicProperty.Trigger)?.View);
    view.PopupContent = context.Child(BasicProperty.Content)?.View;
  }

  public sealed class ModalView : ContentView
  {
    private readonly ILogger logger;
    private IActivatableView? hookedTrigger;
    private bool isOpen;

    public ModalView(ILogger logger)
    {
      this.logger = logger;
      var tap = new TapGestureRecognizer();
      tap.Tapped += (_, _) => Open();
      GestureRecognizers.Add(tap);
    }

    /// <summary>The rendered content. It stays out of the tree until the popup opens.</summary>
    public View? PopupContent { get; set; }

    public bool IsOpen => isOpen;

    public void SetTrigger(View? trigger)
    {
      if (hookedTrigger is not null && !ReferenceEquals(hookedTrigger, trigger))
      {
        hookedTrigger.Activated -= OnTriggerActivated;
        hookedTrigger = null;
      }

      if (trigger is IActivatableView activatable && !ReferenceEquals(hookedTrigger, activatable))
      {
        activatable.Activated += OnTriggerActivated;
        hookedTrigger = activatable;
      }


      ViewPlacement.SetContent(this, trigger);
    }

    private void OnTriggerActivated(object? sender, EventArgs e) => Open();

    // A trigger button and the tap on this view can both fire for one tap; the open flag keeps one popup.
    private async void Open()
    {
      // A trigger that a failed check disabled does not open the popup.
      if (isOpen || PopupContent is not { } content || Content is View { IsEnabled: false })
      {
        return;
      }

      if (FindPage() is not { } page)
      {
        logger.LogWarning("[A2UI] A Modal has no page to open on");
        return;
      }

      isOpen = true;
      var scroll = new ScrollView();
      try
      {
        ViewPlacement.SetContent(scroll, content);
        await page.ShowPopupAsync(new Popup { Padding = BasicTheme.CardPadding, Content = scroll }, PopupOptions.Empty, CancellationToken.None);
      }
      catch (Exception exception)
      {
        logger.LogError(exception, "[A2UI] A Modal failed to open");
      }
      finally
      {
        scroll.Content = null;
        isOpen = false;
      }
    }

    private Page? FindPage()
    {
      for (Element? element = this; element is not null; element = element.Parent)
      {
        if (element is Page page)
        {
          return page;
        }
      }

      return null;
    }
  }
}
