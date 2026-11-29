namespace CodeSoupCafe.Maui.Controls;

using System.Globalization;
using CodeSoupCafe.Maui.Graphics;
using CodeSoupCafe.Maui.Infrastructure.Resources;
using Plugin.Maui.Calendar.Interfaces;
using Plugin.Maui.Calendar.Models;
using PackageCalendar = Plugin.Maui.Calendar.Controls.Calendar;

/// <summary>A tapped day, or the first and last day on screen.</summary>
public sealed class CalendarRangeEventArgs(DateTime start, DateTime end) : EventArgs
{
  public DateTime Start { get; } = start;

  public DateTime End { get; } = end;
}

/// <summary>A month, a week, or one day's events, on Plugin.Maui.Calendar with the library theme (CscCalendarStyle) on a themed surface.</summary>
public class CalendarView : ContentView
{
  public const string StyleKey = "CscCalendarStyle";
  public const string SurfaceStyleKey = "CscCalendarSurfaceStyle";
  public const string TitleStyleKey = "CscCalendarTitleStyle";
  public const string ArrowStyleKey = "CscCalendarArrowStyle";
  public const string PickerStyleKey = "CscCalendarPickerStyle";
  public const string PickerChipStyleKey = "CscCalendarPickerChipStyle";
  private const double ColorBarWidth = 4;
  private const double RowPadding = 8;
  private const double DayHeaderIconSize = 24;
  private const double DayTitleFontSize = 18;
  private const double BackArrowRotation = 180;
  private const int YearSpan = 100;
  private const int MonthsInYear = 12;
  private const string LongDateFormat = "D";

  public static readonly BindableProperty EventsProperty = BindableProperty.Create(
    nameof(Events),
    typeof(IReadOnlyList<CalendarEvent>),
    typeof(CalendarView),
    propertyChanged: (bindable, _, _) => ((CalendarView)bindable).ApplyEvents());

  public static readonly BindableProperty ModeProperty = BindableProperty.Create(
    nameof(Mode),
    typeof(CalendarViewMode),
    typeof(CalendarView),
    CalendarViewMode.Month,
    propertyChanged: (bindable, _, _) => ((CalendarView)bindable).ApplyMode());

  public static readonly BindableProperty SelectedDateProperty = BindableProperty.Create(
    nameof(SelectedDate),
    typeof(DateTime?),
    typeof(CalendarView),
    defaultBindingMode: BindingMode.TwoWay,
    propertyChanged: (bindable, _, _) => ((CalendarView)bindable).ShowDay());

  public static readonly BindableProperty ShownDateProperty = BindableProperty.Create(
    nameof(ShownDate),
    typeof(DateTime),
    typeof(CalendarView),
    DateTime.Today,
    defaultBindingMode: BindingMode.TwoWay);

  public static readonly BindableProperty CultureProperty = BindableProperty.Create(
    nameof(Culture),
    typeof(CultureInfo),
    typeof(CalendarView),
    defaultValueCreator: _ => CultureInfo.CurrentCulture,
    propertyChanged: (bindable, _, _) => ((CalendarView)bindable).ApplyCulture());

  public static readonly BindableProperty FirstDayOfWeekProperty = BindableProperty.Create(
    nameof(FirstDayOfWeek),
    typeof(DayOfWeek),
    typeof(CalendarView),
    CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek);

  private readonly Label dayTitle = new() { FontSize = DayTitleFontSize, FontAttributes = FontAttributes.Bold, HorizontalTextAlignment = TextAlignment.Center, VerticalOptions = LayoutOptions.Center };
  private readonly CollectionView dayList;
  private readonly Grid dayView;
  private readonly CalendarHeaderPicker monthPicker = new();
  private readonly CalendarHeaderPicker yearPicker = new();
  private IReadOnlyDictionary<DateTime, IReadOnlyList<CalendarEvent>> eventsByDay = new Dictionary<DateTime, IReadOnlyList<CalendarEvent>>();
  private int[] years = [];

  public CalendarView()
  {
    var eventTemplate = new DataTemplate(CreateEventRow);
    var emptyTemplate = new DataTemplate(() => new Label { Text = GlobalStrings.CalendarNoEvents, Padding = RowPadding * 2, HorizontalTextAlignment = TextAlignment.Center });
    Calendar = new PackageCalendar
    {
      EventsScrollViewVisible = true,
      EventTemplate = eventTemplate,
      EmptyTemplate = emptyTemplate,
      DayTappedCommand = new Command<DateTime>(day => DayTapped?.Invoke(this, new CalendarRangeEventArgs(day, day))),
    };
    Calendar.SetDynamicResource(StyleProperty, StyleKey);
    Calendar.SetBinding(PackageCalendar.SelectedDateProperty, new Binding(nameof(SelectedDate), BindingMode.TwoWay, source: this));
    Calendar.SetBinding(PackageCalendar.ShownDateProperty, new Binding(nameof(ShownDate), BindingMode.TwoWay, source: this));
    Calendar.SetBinding(PackageCalendar.CultureProperty, new Binding(nameof(Culture), source: this));
    Calendar.SetBinding(PackageCalendar.FirstDayOfWeekProperty, new Binding(nameof(FirstDayOfWeek), source: this));
    Calendar.ShownDatesChanged += (_, e) => ShownRangeChanged?.Invoke(this, new CalendarRangeEventArgs(e.VisibleStartDate, e.VisibleEndDate));

    // One header row: previous, the month and year pickers, next. The arrows bind to the package commands, which know the date limits.
    var previousUnit = CreateArrow(isBack: true);
    previousUnit.SetBinding(SvgButton.CommandProperty, new Binding(nameof(PackageCalendar.PrevLayoutUnitCommand), source: Calendar));
    var nextUnit = CreateArrow(isBack: false);
    nextUnit.SetBinding(SvgButton.CommandProperty, new Binding(nameof(PackageCalendar.NextLayoutUnitCommand), source: Calendar));
    var pickers = new HorizontalStackLayout { Spacing = RowPadding, HorizontalOptions = LayoutOptions.Center, Children = { CreateChip(monthPicker), CreateChip(yearPicker) } };
    var monthRow = CreateHeaderRow(pickers, previousUnit, nextUnit);
    // One row instance: the package builds its header once, and a mode change keeps it.
    Calendar.HeaderSectionTemplate = new DataTemplate(() => monthRow);
    monthPicker.SelectedIndexChanged += (_, _) => PickMonth();
    yearPicker.SelectedIndexChanged += (_, _) => PickYear();
    Calendar.PropertyChanged += (_, e) =>
    {
      if (e.PropertyName is nameof(PackageCalendar.Month) or nameof(PackageCalendar.Year))
      {
        ShowMonthAndYear();
      }
      else if (e.PropertyName is nameof(PackageCalendar.MinimumDate) or nameof(PackageCalendar.MaximumDate))
      {
        RebuildYears();
      }
    };

    dayList = new CollectionView { ItemTemplate = eventTemplate, EmptyView = new Label { Text = GlobalStrings.CalendarNoEvents, Padding = RowPadding * 2, HorizontalTextAlignment = TextAlignment.Center } };
    dayTitle.SetDynamicResource(StyleProperty, TitleStyleKey);
    var previousDay = CreateArrow(isBack: true);
    previousDay.Command = new Command(() => MoveDay(-1));
    var nextDay = CreateArrow(isBack: false);
    nextDay.Command = new Command(() => MoveDay(1));
    var header = CreateHeaderRow(dayTitle, previousDay, nextDay);
    dayView = new Grid { RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)] };
    dayView.Add(header, 0, 0);
    dayView.Add(dayList, 0, 1);

    var root = new Grid();
    root.Add(Calendar);
    root.Add(dayView);
    var surface = new Border { Content = root };
    surface.SetDynamicResource(StyleProperty, SurfaceStyleKey);
    Content = surface;
    ShowMonthNames();
    ShowMonthAndYear();
    ApplyMode();
    ShowDay();
  }

  /// <summary>Raised when the user taps an event in any mode.</summary>
  public event EventHandler<CalendarEvent>? EventTapped;

  /// <summary>Raised when the user taps a day in the month or week grid. Start and End are that day.</summary>
  public event EventHandler<CalendarRangeEventArgs>? DayTapped;

  /// <summary>Raised when the first or last day on screen changes: the time to load events for that range.</summary>
  public event EventHandler<CalendarRangeEventArgs>? ShownRangeChanged;

  public IReadOnlyList<CalendarEvent>? Events
  {
    get => (IReadOnlyList<CalendarEvent>?)GetValue(EventsProperty);
    set => SetValue(EventsProperty, value);
  }

  public CalendarViewMode Mode
  {
    get => (CalendarViewMode)GetValue(ModeProperty);
    set => SetValue(ModeProperty, value);
  }

  /// <summary>The selected local day. Day mode shows its events; null shows today.</summary>
  public DateTime? SelectedDate
  {
    get => (DateTime?)GetValue(SelectedDateProperty);
    set => SetValue(SelectedDateProperty, value);
  }

  /// <summary>The month or week on screen.</summary>
  public DateTime ShownDate
  {
    get => (DateTime)GetValue(ShownDateProperty);
    set => SetValue(ShownDateProperty, value);
  }

  public CultureInfo Culture
  {
    get => (CultureInfo)GetValue(CultureProperty);
    set => SetValue(CultureProperty, value);
  }

  public DayOfWeek FirstDayOfWeek
  {
    get => (DayOfWeek)GetValue(FirstDayOfWeekProperty);
    set => SetValue(FirstDayOfWeekProperty, value);
  }

  /// <summary>The package calendar that draws the month and week grid.</summary>
  public PackageCalendar Calendar { get; }

  /// <summary>The events of one local day, in start order.</summary>
  public IReadOnlyList<CalendarEvent> EventsOn(DateTime day) => eventsByDay.TryGetValue(day.Date, out var events) ? events : [];

  private static SvgButton CreateArrow(bool isBack)
  {
    var arrow = new SvgButton { Source = CscIcons.ForwardArrow, IconSize = DayHeaderIconSize, Rotation = isBack ? BackArrowRotation : 0 };
    arrow.SetDynamicResource(StyleProperty, ArrowStyleKey);
    return arrow;
  }

  private static Border CreateChip(CalendarHeaderPicker picker)
  {
    picker.SetDynamicResource(StyleProperty, PickerStyleKey);
    var chip = new Border { Content = picker };
    chip.SetDynamicResource(StyleProperty, PickerChipStyleKey);
    return chip;
  }

  private static Grid CreateHeaderRow(View center, SvgButton previous, SvgButton next)
  {
    var row = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], Padding = RowPadding };
    row.Add(previous, 0);
    row.Add(center, 1);
    row.Add(next, 2);
    return row;
  }

  private void ApplyCulture()
  {
    ShowMonthNames();
    RebuildYears();
    ShowDay();
  }

  private void RebuildYears()
  {
    years = [];
    ShowMonthAndYear();
  }

  // Culture month names, first letter upper, as the package writes its own month label.
  private void ShowMonthNames()
  {
    monthPicker.ItemsSource = Culture.DateTimeFormat.MonthNames.Take(MonthsInYear).Select(name => Culture.TextInfo.ToTitleCase(name)).ToList();
    monthPicker.SelectedIndex = Calendar.Month - 1;
  }

  // The year list centers on the shown year inside the date limits, and moves only when an arrow leaves it.
  private void ShowMonthAndYear()
  {
    if (monthPicker.SelectedIndex != Calendar.Month - 1)
    {
      monthPicker.SelectedIndex = Calendar.Month - 1;
    }

    var index = Array.IndexOf(years, Calendar.Year);
    if (index < 0)
    {
      var first = Math.Max(Calendar.MinimumDate.Year, Calendar.Year - YearSpan);
      var last = Math.Min(Calendar.MaximumDate.Year, Calendar.Year + YearSpan);
      years = Enumerable.Range(first, last - first + 1).ToArray();
      yearPicker.ItemsSource = years.Select(year => year.ToString(Culture)).ToList();
      index = Array.IndexOf(years, Calendar.Year);
    }

    if (yearPicker.SelectedIndex != index)
    {
      yearPicker.SelectedIndex = index;
    }
  }

  private void PickMonth()
  {
    if (monthPicker.SelectedIndex >= 0 && monthPicker.SelectedIndex + 1 != Calendar.Month)
    {
      Calendar.Month = monthPicker.SelectedIndex + 1;
    }
  }

  private void PickYear()
  {
    if (yearPicker.SelectedIndex >= 0 && years[yearPicker.SelectedIndex] != Calendar.Year)
    {
      Calendar.Year = years[yearPicker.SelectedIndex];
    }
  }

  private View CreateEventRow()
  {
    var bar = new BoxView { WidthRequest = ColorBarWidth };
    bar.SetBinding(BoxView.ColorProperty, new Binding(nameof(CalendarEvent.Color)));
    var title = new Label { FontAttributes = FontAttributes.Bold };
    title.SetBinding(Label.TextProperty, new Binding(nameof(CalendarEvent.Title)));
    var time = new Label { FontSize = 12 };
    time.SetBinding(Label.TextProperty, new Binding(nameof(CalendarEvent.TimeRangeText)));
    var row = new Grid { Padding = RowPadding, ColumnSpacing = RowPadding, ColumnDefinitions = [new ColumnDefinition(ColorBarWidth), new ColumnDefinition(GridLength.Star)] };
    row.Add(bar, 0);
    row.Add(new VerticalStackLayout { Children = { title, time } }, 1);
    var tap = new TapGestureRecognizer();
    tap.Tapped += (_, _) =>
    {
      if (row.BindingContext is CalendarEvent calendarEvent)
      {
        EventTapped?.Invoke(this, calendarEvent);
      }
    };
    row.GestureRecognizers.Add(tap);
    return row;
  }

  // Each day's list brings one dot color per event (at most five, as the package draws); an event with no color uses the themed dot color.
  private void ApplyEvents()
  {
    eventsByDay = CalendarEventDays.Group(Events ?? [], TimeZoneInfo.Local);
    var collection = new EventCollection();
    foreach (var (day, events) in eventsByDay)
    {
      collection[day] = new DayEvents(events, events.Select(calendarEvent => calendarEvent.Color ?? Calendar.EventIndicatorColor).Take(DayEvents.MaximumDots).ToArray());
    }

    Calendar.Events = collection;
    ShowDay();
  }

  private void ApplyMode()
  {
    var settings = CalendarModeSettings.For(Mode);
    Calendar.CalendarLayout = settings.Layout;
    Calendar.IsVisible = settings.ShowsDayGrid;
    dayView.IsVisible = !settings.ShowsDayGrid;
  }

  private void ShowDay()
  {
    var day = (SelectedDate ?? DateTime.Today).Date;
    dayTitle.Text = day.ToString(LongDateFormat, Culture);
    dayList.ItemsSource = EventsOn(day);
  }

  private void MoveDay(int days)
  {
    var day = (SelectedDate ?? DateTime.Today).Date.AddDays(days);
    SelectedDate = day;
    ShownDate = day;
  }

  /// <summary>One day's events, with their dot colors.</summary>
  private sealed class DayEvents(IEnumerable<CalendarEvent> events, IReadOnlyList<Color> colors) : List<CalendarEvent>(events), IMultiEventDay
  {
    public const int MaximumDots = 5;

    public IReadOnlyList<Color> Colors { get; set; } = colors;
  }
}
