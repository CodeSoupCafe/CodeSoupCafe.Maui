namespace CodeSoupCafe.Maui.Controls;

using Microsoft.Extensions.Logging;

/// <summary>A Label whose text a long press or a double tap selects. With an app <see cref="ITextSelectionMenu"/>, a selection opens the nearest <see cref="ActionMenuOverlay"/> with its rows; without one, the system menu shows.</summary>
public class SelectableLabel : Label, ITextSelectionSource
{
  public static readonly BindableProperty IsTextSelectableProperty = BindableProperty.Create(
    nameof(IsTextSelectable),
    typeof(bool),
    typeof(SelectableLabel),
    true);

  private ActionMenuOverlay? openMenu;

  /// <summary>On by default. Off only where a tap on the text must reach the row behind it. The platform mapping reads it when the handler connects.</summary>
  public bool IsTextSelectable
  {
    get => (bool)GetValue(IsTextSelectableProperty);
    set => SetValue(IsTextSelectableProperty, value);
  }

  /// <summary>The app's selection rows, or null when the app registers none. Built at the first selection, not at connect.</summary>
  public static ITextSelectionMenu? SelectionMenu => IPlatformApplication.Current?.Services?.GetService<ITextSelectionMenu>();

  /// <summary>True when the app registers selection rows. The platform mapping asks at connect, so nothing is built then.</summary>
  public static bool HasSelectionMenu(IServiceProvider? services) =>
    services?.GetService<IServiceProviderIsService>()?.IsService(typeof(ITextSelectionMenu)) == true;

  /// <summary>True while this label's selection menu shows. The platform mapping moves it after a scroll.</summary>
  public bool IsSelectionMenuOpen => openMenu is { IsOpen: true } menu && menu.Context == this;

  /// <summary>The platform mapping listens and drops the native selection when the menu closes.</summary>
  public event EventHandler? ClearSelectionRequested;

  /// <summary>The platform mapping listens and selects the whole native text.</summary>
  public event EventHandler? SelectAllRequested;

  /// <summary>Called by the platform mapping on the UI thread. The texts index the rendered text, never the Markdown source; the position is under the selection start, in this label's units.</summary>
  public void RaiseTextSelected(string textFromSelectionStart, string selectedText, Point selectionPosition)
  {
    var menu = ActionMenuOverlay.FindFor(this);
    if (menu is null || SelectionMenu is not { } selectionMenu)
    {
      Logger?.LogDebug("SelectableLabel: no menu overlay on this page, so the selection shows no menu");
      return;
    }

    var selection = new TextSelection(textFromSelectionStart, selectedText, this, BindingContext);
    // A changed selection opens the same menu again; one subscription is enough.
    menu.Closed -= OnMenuClosed;
    menu.Closed += OnMenuClosed;
    openMenu = menu;
    menu.Open(selectionPosition, this, selectionMenu.Build(selection), this);
  }

  /// <summary>Called by the platform mapping when the native selection ends, such as after a tap elsewhere.</summary>
  public void RaiseSelectionCleared()
  {
    if (openMenu?.Context == this)
    {
      openMenu.Close();
    }
  }

  public void ClearSelection() => ClearSelectionRequested?.Invoke(this, EventArgs.Empty);

  public void SelectAll() => SelectAllRequested?.Invoke(this, EventArgs.Empty);

  private static ILogger<SelectableLabel>? Logger => IPlatformApplication.Current?.Services?.GetService<ILogger<SelectableLabel>>();

  // The native selection ends with the menu, unless the row that ran keeps it.
  private void OnMenuClosed(object? sender, ActionMenuClosedEventArgs e)
  {
    if (sender is ActionMenuOverlay menu)
    {
      menu.Closed -= OnMenuClosed;
    }

    openMenu = null;
    if (e.Context == this && SelectionMenu?.KeepsSelection(e.RanItem) != true)
    {
      ClearSelection();
    }
  }
}
