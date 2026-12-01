namespace CodeSoupCafe.Maui.Controls;

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

/// <summary>A card that holds toggle icon buttons side by side, with a divider between each pair. One button makes a framed on/off button.</summary>
[ContentProperty(nameof(Buttons))]
public class CardToggleView : Border
{
  public const string StyleKey = "CscToggleCardStyle";
  public const string DividerStyleKey = "CscToggleDividerStyle";

  // The extra room needed to show the titles, so a rounding gap never flips them on and off.
  public const double ShowTextMargin = 8;

  public static readonly BindableProperty RoomViewProperty = BindableProperty.Create(
    nameof(RoomView),
    typeof(View),
    typeof(CardToggleView),
    propertyChanged: (bindable, oldValue, newValue) => ((CardToggleView)bindable).OnRoomViewChanged((View?)oldValue, (View?)newValue));

  public static readonly BindableProperty RoomMinimumWidthProperty = BindableProperty.Create(
    nameof(RoomMinimumWidth),
    typeof(double),
    typeof(CardToggleView),
    0.0,
    propertyChanged: (bindable, _, _) => ((CardToggleView)bindable).UpdateTextShown());

  public static readonly BindableProperty IsTextAlwaysShownProperty = BindableProperty.Create(
    nameof(IsTextAlwaysShown),
    typeof(bool),
    typeof(CardToggleView),
    false,
    propertyChanged: (bindable, _, _) => ((CardToggleView)bindable).UpdateTextShown());

  public static readonly BindableProperty IsTextShownOnlyWhenOnProperty = BindableProperty.Create(
    nameof(IsTextShownOnlyWhenOn),
    typeof(bool),
    typeof(CardToggleView),
    false,
    propertyChanged: (bindable, _, _) => ((CardToggleView)bindable).UpdateTextShown());

  private readonly Grid row = new() { ColumnSpacing = 0 };
  private bool isTextShown;

  public CardToggleView()
  {
    this.SetDynamicResource(StyleProperty, StyleKey);
    Buttons.CollectionChanged += OnButtonsChanged;
    Content = row;
  }

  /// <summary>The buttons, in order. Each owner binds every button's IsOn and Command.</summary>
  public ObservableCollection<ToggleIconButton> Buttons { get; } = [];

  /// <summary>The flexible neighbor in the same row, such as a star column. Its measured width is the room for the button titles. Without it the buttons show icons only.</summary>
  public View? RoomView
  {
    get => (View?)GetValue(RoomViewProperty);
    set => SetValue(RoomViewProperty, value);
  }

  /// <summary>The width the room view keeps for its own content while the titles show. An empty room view layout keeps none.</summary>
  public double RoomMinimumWidth
  {
    get => (double)GetValue(RoomMinimumWidthProperty);
    set => SetValue(RoomMinimumWidthProperty, value);
  }

  /// <summary>Shows the titles at every width, for a row that scrolls. The room view is then not used.</summary>
  public bool IsTextAlwaysShown
  {
    get => (bool)GetValue(IsTextAlwaysShownProperty);
    set => SetValue(IsTextAlwaysShownProperty, value);
  }

  /// <summary>Shows the title of the on button only; the other buttons show icons only. The room view is then not used. IsTextAlwaysShown wins over it.</summary>
  public bool IsTextShownOnlyWhenOn
  {
    get => (bool)GetValue(IsTextShownOnlyWhenOnProperty);
    set => SetValue(IsTextShownOnlyWhenOnProperty, value);
  }

  /// <summary>Shows the titles while the room view has width for them, and icons only when it has not.</summary>
  public void UpdateTextShown()
  {
    if (IsTextAlwaysShown)
    {
      SetTextShown(Buttons.Any(button => button.HasText));
      return;
    }

    if (IsTextShownOnlyWhenOn)
    {
      foreach (var button in Buttons)
      {
        button.IsTextShown = button.IsOn && button.HasText;
      }

      // Not all titles show, so the room mode starts from its stricter test if the mode turns off.
      isTextShown = false;
      return;
    }

    if (RoomView is not { } room)
    {
      SetTextShown(false);
      return;
    }

    if (room.Width < 0) return;

    var minimum = room is Layout { Count: 0 } ? 0 : RoomMinimumWidth;

    // While shown, the room already gave up the title width; zero room means the row overflows.
    var show = isTextShown
      ? room.Width > minimum
      : room.Width > minimum + Buttons.Sum(button => button.MeasureTextWidth()) + ShowTextMargin;
    SetTextShown(show && Buttons.Any(button => button.HasText));
  }

  private void SetTextShown(bool show)
  {
    isTextShown = show;
    foreach (var button in Buttons)
    {
      button.IsTextShown = show;
    }
  }

  private void OnRoomViewChanged(View? oldRoom, View? newRoom)
  {
    if (oldRoom is not null)
    {
      oldRoom.SizeChanged -= OnRoomChanged;
      oldRoom.ChildAdded -= OnRoomChanged;
      oldRoom.ChildRemoved -= OnRoomChanged;
    }

    if (newRoom is not null)
    {
      newRoom.SizeChanged += OnRoomChanged;
      newRoom.ChildAdded += OnRoomChanged;
      newRoom.ChildRemoved += OnRoomChanged;
    }

    UpdateTextShown();
  }

  private void OnRoomChanged(object? sender, EventArgs eventArgs) => UpdateTextShown();

  private void OnButtonsChanged(object? sender, NotifyCollectionChangedEventArgs eventArgs)
  {
    BuildRow();
    UpdateTextShown();
  }

  // In on-only mode a button's on state or title picks which title shows.
  private void OnButtonPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
  {
    if (!IsTextShownOnlyWhenOn) return;

    if (eventArgs.PropertyName == ToggleIconButton.IsOnProperty.PropertyName
      || eventArgs.PropertyName == ToggleIconButton.TextProperty.PropertyName)
    {
      UpdateTextShown();
    }
  }

  private void BuildRow()
  {
    foreach (var oldButton in row.Children.OfType<ToggleIconButton>())
    {
      oldButton.PropertyChanged -= OnButtonPropertyChanged;
    }

    row.Clear();
    row.ColumnDefinitions.Clear();
    for (var index = 0; index < Buttons.Count; index++)
    {
      if (index > 0)
      {
        AddColumn(CreateDivider());
      }

      AddColumn(Buttons[index]);
      Buttons[index].PropertyChanged += OnButtonPropertyChanged;
    }
  }

  private void AddColumn(View view)
  {
    row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
    row.Add(view, row.ColumnDefinitions.Count - 1);
  }

  private static BoxView CreateDivider()
  {
    var divider = new BoxView();
    divider.SetDynamicResource(StyleProperty, DividerStyleKey);
    return divider;
  }
}
