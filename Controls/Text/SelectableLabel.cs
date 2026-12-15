namespace CodeSoupCafe.Maui.Controls;

using System.Diagnostics;
using Microsoft.Extensions.Logging;

/// <summary>A Label whose text a long press or a double tap selects. With an app <see cref="ITextSelectionMenu"/>, a selection opens the nearest <see cref="ActionMenuOverlay"/> with its rows, or the native menu with them on iOS; without one, the system menu shows.</summary>
public class SelectableLabel : Label, ITextSelectionSource
{
  public static readonly BindableProperty IsTextSelectableProperty = BindableProperty.Create(
    nameof(IsTextSelectable),
    typeof(bool),
    typeof(SelectableLabel),
    true);

  public static readonly BindableProperty PillLabelsProperty = BindableProperty.Create(
    nameof(PillLabels),
    typeof(IReadOnlyDictionary<string, string>),
    typeof(SelectableLabel));

  public static readonly BindableProperty PillColorProperty = BindableProperty.Create(
    nameof(PillColor),
    typeof(Color),
    typeof(SelectableLabel),
    Colors.Transparent);

  public static readonly BindableProperty PillTextColorProperty = BindableProperty.Create(
    nameof(PillTextColor),
    typeof(Color),
    typeof(SelectableLabel),
    Colors.Black);

  public static readonly BindableProperty PillTappedCommandProperty = BindableProperty.Create(
    nameof(PillTappedCommand),
    typeof(System.Windows.Input.ICommand),
    typeof(SelectableLabel));

  private ActionMenuOverlay? openMenu;
  private bool isBubbleOpen;
  private TextSelection? lastSelection;
  private Point lastMenuPosition;
  private Point lastSelectionEndPosition;
  // True from Select all until the selection shrinks or ends.
  private bool isSelectAllActive;

  /// <summary>On by default. Off only where a tap on the text must reach the row behind it. The platform mapping reads it when the handler connects.</summary>
  public bool IsTextSelectable
  {
    get => (bool)GetValue(IsTextSelectableProperty);
    set => SetValue(IsTextSelectableProperty, value);
  }

  /// <summary>Keys to show as pills, each with its label. A key shows as a pill where it stands as a whole word in the shown text.</summary>
  public IReadOnlyDictionary<string, string>? PillLabels
  {
    get => (IReadOnlyDictionary<string, string>?)GetValue(PillLabelsProperty);
    set => SetValue(PillLabelsProperty, value);
  }

  public Color PillColor
  {
    get => (Color)GetValue(PillColorProperty);
    set => SetValue(PillColorProperty, value);
  }

  public Color PillTextColor
  {
    get => (Color)GetValue(PillTextColorProperty);
    set => SetValue(PillTextColorProperty, value);
  }

  /// <summary>Runs with the pill's key when the user taps a pill.</summary>
  public System.Windows.Input.ICommand? PillTappedCommand
  {
    get => (System.Windows.Input.ICommand?)GetValue(PillTappedCommandProperty);
    set => SetValue(PillTappedCommandProperty, value);
  }

  /// <summary>Runs <see cref="PillTappedCommand"/> for the tapped key. The platform code calls it.</summary>
  public void RaisePillTapped(string key)
  {
    if (PillTappedCommand is { } command && command.CanExecute(key))
    {
      command.Execute(key);
    }
  }

  /// <summary>The app's selection rows, or null when the app registers none. Built at the first selection, not at connect.</summary>
  public static ITextSelectionMenu? SelectionMenu => IPlatformApplication.Current?.Services?.GetService<ITextSelectionMenu>();

  /// <summary>True when the app registers selection rows. The platform mapping asks at connect, so nothing is built then.</summary>
  public static bool HasSelectionMenu(IServiceProvider? services) =>
    services?.GetService<IServiceProviderIsService>()?.IsService(typeof(ITextSelectionMenu)) == true;

  /// <summary>True while this label's selection menu or its bubble shows. The platform mapping moves it after a scroll.</summary>
  public bool IsSelectionMenuOpen => openMenu is { IsOpen: true } menu && menu.Context == this;

  /// <summary>The platform mapping listens and drops the native selection when the menu closes.</summary>
  public event EventHandler? ClearSelectionRequested;

  /// <summary>The platform mapping listens and selects the whole native text.</summary>
  public event EventHandler? SelectAllRequested;

  /// <summary>A platform whose menu is native (iOS) listens and shows that menu again when the bubble is tapped. With no listener, the bubble opens the overlay menu.</summary>
  public event EventHandler? NativeMenuRequested;

  /// <summary>The text the native view shows: the spans joined, or the plain text. Selection indexes count in it.</summary>
  public string RenderedText => FormattedText?.ToString() ?? Text ?? string.Empty;

  internal static ILogger<SelectableLabel>? Logger => IPlatformApplication.Current?.Services?.GetService<ILogger<SelectableLabel>>();

  /// <summary>Called by the platform mapping on the UI thread when a selection settles. The start indexes the rendered text, never the Markdown source; the positions are under the selection start and at the selection end, in this label's units.</summary>
  public void RaiseTextSelected(string selectedText, int selectionStart, Point menuPosition, Point selectionEndPosition)
  {
    var menu = ActionMenuOverlay.FindFor(this);
    if (menu is null || SelectionMenu is not { } selectionMenu)
    {
      Logger?.LogDebug("SelectableLabel: no menu overlay on this page, so the selection shows no menu");
      return;
    }

    // A scroll reports the same selection again; what shows only moves, so nothing is built again.
    var isSameSelection = selectionStart >= 0
      && lastSelection is { } last
      && last.SelectionStart == selectionStart
      && last.SelectedText.Length == selectedText.Length;
    lastSelection = CreateSelection(selectedText, selectionStart);
    lastMenuPosition = menuPosition;
    lastSelectionEndPosition = selectionEndPosition;
    if (isSameSelection && IsSelectionMenuOpen)
    {
      menu.MoveTo(isBubbleOpen ? selectionEndPosition : menuPosition);
      return;
    }

    OpenMenu(menu, selectionMenu, lastSelection);
  }

  /// <summary>Called by the platform mapping when the native selection ends, such as after a tap elsewhere. The menu or the bubble closes.</summary>
  public void RaiseSelectionCleared()
  {
    lastSelection = null;
    isSelectAllActive = false;
    if (openMenu?.Context == this)
    {
      openMenu.Close();
    }
  }

  /// <summary>A selection of this label's rendered text, for the app rows. It is a whole-source selection only after Select all, never when the user drags over a whole short text.</summary>
  public TextSelection CreateSelection(string selectedText, int selectionStart)
  {
    ArgumentNullException.ThrowIfNull(selectedText);
    var coversWholeText = selectionStart == 0 && LineBreakNormalizedLength(selectedText) >= LineBreakNormalizedLength(RenderedText);
    // A smaller selection ends the Select all; a scroll report of the same whole selection keeps it.
    isSelectAllActive &= coversWholeText;
    return new TextSelection(selectedText, selectionStart, this, BindingContext, isSelectAllActive);
  }

  // A platform may report a selection with "\r\n" pairs counted as one character.
  private static int LineBreakNormalizedLength(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).Length;

  /// <summary>Called by a native menu (iOS) after the user taps an app row. The row keeps the selection with a bubble, or it ends the selection. The end position is read after the row runs.</summary>
  public void RunSelectionRow(NavigationLink row, Func<Point> selectionEndPosition)
  {
    ArgumentNullException.ThrowIfNull(row);
    ArgumentNullException.ThrowIfNull(selectionEndPosition);
    row.Run();
    if (SelectionMenu?.KeepsSelection(row) != true)
    {
      ClearSelection();
      return;
    }

    lastSelectionEndPosition = selectionEndPosition();
    if (ActionMenuOverlay.FindFor(this) is { } menu)
    {
      OpenBubble(menu);
    }
  }

  /// <summary>Closes the bubble and keeps the selection, such as when the native menu shows again.</summary>
  public void HideSelectionBubble()
  {
    if (!isBubbleOpen || openMenu is not { } menu)
    {
      return;
    }

    isBubbleOpen = false;
    menu.Closed -= OnMenuClosed;
    openMenu = null;
    if (menu.Context == this)
    {
      menu.Close();
    }
  }

  public void ClearSelection() => ClearSelectionRequested?.Invoke(this, EventArgs.Empty);

  public void SelectAll()
  {
    isSelectAllActive = true;
    SelectAllRequested?.Invoke(this, EventArgs.Empty);
  }

  public string TextFrom(int index)
  {
    ArgumentOutOfRangeException.ThrowIfNegative(index);
    var text = RenderedText;
    return index < text.Length ? text[index..] : string.Empty;
  }

  private void OpenMenu(ActionMenuOverlay menu, ITextSelectionMenu selectionMenu, TextSelection selection)
  {
    var started = Stopwatch.GetTimestamp();
    // A changed selection opens the same menu again; one subscription is enough.
    menu.Closed -= OnMenuClosed;
    menu.Closed += OnMenuClosed;
    openMenu = menu;
    isBubbleOpen = false;
    menu.Open(lastMenuPosition, this, [.. selectionMenu.Build(selection), .. SystemTextActions.For(selection)], this);
    Logger?.LogInformation(
      "SelectableLabel: the selection menu opened in {Milliseconds:F1} ms for {SelectedLength} selected characters",
      Stopwatch.GetElapsedTime(started).TotalMilliseconds,
      selection.SelectedText.Length);
  }

  private void OpenBubble(ActionMenuOverlay menu)
  {
    menu.Closed -= OnMenuClosed;
    menu.Closed += OnMenuClosed;
    openMenu = menu;
    isBubbleOpen = true;
    menu.OpenBubble(lastSelectionEndPosition, this, OnBubbleTapped, this);
  }

  // The same selection opens its menu again: the native one where the platform owns it, else the overlay.
  private void OnBubbleTapped()
  {
    if (NativeMenuRequested is { } showNativeMenu)
    {
      HideSelectionBubble();
      showNativeMenu(this, EventArgs.Empty);
      return;
    }

    if (openMenu is { } menu && lastSelection is { } selection && SelectionMenu is { } selectionMenu)
    {
      OpenMenu(menu, selectionMenu, selection);
    }
  }

  // The native selection ends with the menu, unless the row that ran keeps it; then the bubble shows.
  private void OnMenuClosed(object? sender, ActionMenuClosedEventArgs e)
  {
    // Another owner's menu closes as this label's menu opens over it; this label's subscription and state stay.
    if (e.Context != this)
    {
      return;
    }

    if (sender is ActionMenuOverlay menu)
    {
      menu.Closed -= OnMenuClosed;
    }

    var wasBubble = isBubbleOpen;
    openMenu = null;
    isBubbleOpen = false;

    if (!wasBubble && SelectionMenu?.KeepsSelection(e.RanItem) == true)
    {
      if (sender is ActionMenuOverlay overlay)
      {
        OpenBubble(overlay);
      }

      return;
    }

    ClearSelection();
  }
}
