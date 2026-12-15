namespace CodeSoupCafe.Maui.AgentUI.Catalog.Library;

using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using Microsoft.Maui.Controls.Shapes;

/// <summary>One sideways row of fixed-width cards over a data array. Each card shows a title and a caption; a tap runs the action for that card's entry.</summary>
public sealed class CardStripAdapter : ComponentAdapter<CardStripAdapter.CardStripView>
{
  private static readonly Lazy<JsonObject> CardStripSchema = new(BuildSchema);

  public override string ComponentName => LibraryComponent.CardStrip;

  public override JsonObject Schema => (JsonObject)CardStripSchema.Value.DeepClone();

  protected override CardStripView CreateView(ComponentContext context) => new();

  protected override void UpdateView(CardStripView view, ComponentContext context)
  {
    var items = context.Items(LibraryProperty.Items);

    // A list written in place, or a value that is no list, gives no entry scope, so the agent is told.
    if (items.Count == 0 && context.Resolve(context.Node[LibraryProperty.Items]) is not (null or JsonArray { Count: 0 }))
    {
      context.ReportError(A2UIErrorCodes.ValidationFailed, "The items must be a path to an array.");
    }

    var cards = items
      .Select(item => new CardStripCard(item.String(LibraryProperty.Title) ?? string.Empty, item.String(LibraryProperty.Caption) ?? string.Empty))
      .ToArray();
    view.Show(cards, context.Node[BasicProperty.Action] is null ? null : index => items[index].RunAction(BasicProperty.Action));
  }

  private static JsonObject BuildSchema() => new()
  {
    ["type"] = "object",
    ["description"] = "One sideways row of fixed-width cards over a list. Each card shows a title and a caption. A tap on a card runs the action for that card's entry.",
    ["properties"] = new JsonObject
    {
      ["component"] = new JsonObject { ["const"] = LibraryComponent.CardStrip },
      [LibraryProperty.Items] = CommonSchema.Reference("DataBinding", "The path of the list. One card shows for each entry."),
      [LibraryProperty.Title] = CommonSchema.Reference("DynamicString", "The card title. A relative path reads the card's entry."),
      [LibraryProperty.Caption] = CommonSchema.Reference("DynamicString", "An optional short line under the title. A relative path reads the card's entry."),
      [BasicProperty.Action] = CommonSchema.Reference("Action", "Runs on a tap on a card. A relative path in it reads the tapped card's entry."),
      ["weight"] = CommonSchema.Weight(),
    },
    ["required"] = new JsonArray("component", LibraryProperty.Items, LibraryProperty.Title),
  };

  /// <summary>The text of one card.</summary>
  public readonly record struct CardStripCard(string Title, string Caption);

  /// <summary>The row of cards. The same cards again keep their views, so a data update that changes no card text draws nothing.</summary>
  public sealed class CardStripView : ScrollView
  {
    private const int TitleMaximumLines = 2;

    private readonly HorizontalStackLayout row = new() { Spacing = BasicTheme.Spacing };
    private IReadOnlyList<CardStripCard> shownCards = [];
    private bool shownAsTappable;
    private Action<int>? tapped;

    public CardStripView()
    {
      Orientation = ScrollOrientation.Horizontal;
      HorizontalScrollBarVisibility = ScrollBarVisibility.Never;
      Content = row;
    }

    /// <summary>The cards the row shows now, in order.</summary>
    public IReadOnlyList<CardStripCard> ShownCards => shownCards;

    /// <summary>Shows one card for each entry. <paramref name="cardTapped"/> runs with the card's index; null makes the cards plain.</summary>
    public void Show(IReadOnlyList<CardStripCard> cards, Action<int>? cardTapped)
    {
      ArgumentNullException.ThrowIfNull(cards);
      tapped = cardTapped;
      var isTappable = cardTapped is not null;
      if (cards.SequenceEqual(shownCards) && isTappable == shownAsTappable)
      {
        return;
      }

      shownCards = cards;
      shownAsTappable = isTappable;
      row.Children.Clear();
      for (var index = 0; index < cards.Count; index++)
      {
        row.Children.Add(CreateCard(cards[index], index, isTappable));
      }
    }

    /// <summary>Runs the tap of the card at <paramref name="index"/>, as the user's tap does.</summary>
    public void Tap(int index) => tapped?.Invoke(index);

    private Border CreateCard(CardStripCard card, int index, bool isTappable)
    {
      var title = new Label { Text = card.Title, MaxLines = TitleMaximumLines, LineBreakMode = LineBreakMode.TailTruncation };
      if (isTappable)
      {
        title.SetAppThemeColor(Label.TextColorProperty, BasicTheme.PrimaryLight, BasicTheme.PrimaryDark);
      }
      else
      {
        title.SetAppThemeColor(Label.TextColorProperty, BasicTheme.TextLight, BasicTheme.TextDark);
      }

      var text = new VerticalStackLayout { Children = { title } };
      if (card.Caption.Length > 0)
      {
        var caption = new Label { Text = card.Caption, FontSize = BasicTheme.CaptionFontSize, MaxLines = 1, LineBreakMode = LineBreakMode.TailTruncation };
        caption.SetAppThemeColor(Label.TextColorProperty, BasicTheme.MutedLight, BasicTheme.MutedDark);
        text.Children.Add(caption);
      }

      var view = new Border
      {
        WidthRequest = LibraryTheme.CardStripCardWidth,
        Padding = BasicTheme.Spacing,
        StrokeThickness = 1,
        StrokeShape = new RoundRectangle { CornerRadius = BasicTheme.ButtonCornerRadius },
        Content = text,
      };
      view.SetAppThemeColor(BackgroundColorProperty, BasicTheme.CardLight, BasicTheme.CardDark);
      view.SetAppTheme<Brush>(Border.StrokeProperty, new SolidColorBrush(BasicTheme.OutlineLight), new SolidColorBrush(BasicTheme.OutlineDark));
      SemanticProperties.SetDescription(view, card.Title);
      if (card.Caption.Length > 0)
      {
        SemanticProperties.SetHint(view, card.Caption);
      }

      if (isTappable)
      {
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => Tap(index);
        view.GestureRecognizers.Add(tap);
      }

      return view;
    }
  }
}
