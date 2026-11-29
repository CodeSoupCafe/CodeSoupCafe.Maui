namespace CodeSoupCafe.Maui.Platforms.Windows;

using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;

/// <summary>A <see cref="SelectableLabel"/> gets a selectable TextBlock. With an app menu, the label reports a selection when the pointer lifts and its end when it clears.</summary>
public static class SelectableLabelMapping
{
  public static void Register() =>
    LabelHandler.Mapper.AppendToMapping(nameof(SelectableLabel), (handler, view) =>
    {
      if (view is not SelectableLabel { IsTextSelectable: true } label || handler.PlatformView is not TextBlock textBlock)
      {
        return;
      }

      textBlock.IsTextSelectionEnabled = true;
      // With no app menu, the TextBlock keeps its own context menu.
      if (!SelectableLabel.HasSelectionMenu(handler.MauiContext?.Services))
      {
        return;
      }

      // SelectionChanged fires on every drag step; the menu opens once, when the pointer lifts. The selecting TextBlock may mark the release handled.
      var pointerReleased = new PointerEventHandler((_, _) => Report(label, textBlock));
      textBlock.AddHandler(UIElement.PointerReleasedEvent, pointerReleased, handledEventsToo: true);
      textBlock.SelectionChanged += OnSelectionChanged;
      label.ClearSelectionRequested += OnClearSelectionRequested;
      label.SelectAllRequested += OnSelectAllRequested;
      label.HandlerChanging += OnHandlerChanging;

      void OnSelectionChanged(object sender, RoutedEventArgs e)
      {
        if (string.IsNullOrEmpty(textBlock.SelectedText))
        {
          label.RaiseSelectionCleared();
        }
      }

      void OnClearSelectionRequested(object? sender, EventArgs e) => textBlock.Select(textBlock.ContentStart, textBlock.ContentStart);

      // No pointer lifts after select all, so the new selection reports here.
      void OnSelectAllRequested(object? sender, EventArgs e)
      {
        textBlock.SelectAll();
        Report(label, textBlock);
      }

      // Any handler change retires this TextBlock, so nothing may keep the label and the view alive.
      void OnHandlerChanging(object? sender, HandlerChangingEventArgs e)
      {
        textBlock.RemoveHandler(UIElement.PointerReleasedEvent, pointerReleased);
        textBlock.SelectionChanged -= OnSelectionChanged;
        label.ClearSelectionRequested -= OnClearSelectionRequested;
        label.SelectAllRequested -= OnSelectAllRequested;
        label.HandlerChanging -= OnHandlerChanging;
      }
    });

  private static void Report(SelectableLabel label, TextBlock textBlock)
  {
    var selectedText = NormalizeLineBreaks(textBlock.SelectedText);
    if (string.IsNullOrEmpty(selectedText))
    {
      return;
    }

    // A formatted TextBlock keeps its text in inlines, so the rendered text comes from the label. Only the start index goes on; the text after it is read on a tap.
    var rawText = label.RenderedText;
    var renderedText = NormalizeLineBreaks(rawText);
    var start = SelectionStartIndex(textBlock, renderedText, selectedText);
    label.RaiseTextSelected(selectedText, start >= 0 ? RawIndex(rawText, start) : start, SelectionStartPosition(textBlock), SelectionEndPosition(textBlock));
  }

  // The label indexes its own text, where a "\r\n" pair is two characters; the normalized text counts it as one.
  private static int RawIndex(string rawText, int normalizedIndex)
  {
    var counted = 0;
    for (var index = 0; index < rawText.Length; index++)
    {
      if (counted == normalizedIndex)
      {
        return index;
      }

      if (rawText[index] != '\r' || index + 1 >= rawText.Length || rawText[index + 1] != '\n')
      {
        counted++;
      }
    }

    return rawText.Length;
  }

  // The pointer offset finds a repeated word at the right place; inline markers can shift it, so a mismatch searches the text.
  private static int SelectionStartIndex(TextBlock textBlock, string renderedText, string selectedText)
  {
    var offset = (textBlock.SelectionStart?.Offset ?? -1) - textBlock.ContentStart.Offset;
    if (offset >= 0 && offset <= renderedText.Length - selectedText.Length
      && string.CompareOrdinal(renderedText, offset, selectedText, 0, selectedText.Length) == 0)
    {
      return offset;
    }

    return renderedText.IndexOf(selectedText, StringComparison.Ordinal);
  }

  // Under the first selected character; the label's bottom-left when the layout gives no box.
  private static Point SelectionStartPosition(TextBlock textBlock)
  {
    var box = textBlock.SelectionStart?.GetCharacterRect(LogicalDirection.Forward);
    return box is { IsEmpty: false } rect
      ? new Point(rect.X, rect.Y + rect.Height)
      : new Point(0, textBlock.ActualHeight);
  }

  // Under the last selected character, for the bubble; the label's bottom-right when the layout gives no box.
  private static Point SelectionEndPosition(TextBlock textBlock)
  {
    var box = textBlock.SelectionEnd?.GetCharacterRect(LogicalDirection.Backward);
    return box is { IsEmpty: false } rect
      ? new Point(rect.X + rect.Width, rect.Y + rect.Height)
      : new Point(textBlock.ActualWidth, textBlock.ActualHeight);
  }

  // The TextBlock reports selections with carriage returns; the spans join with line feeds.
  private static string NormalizeLineBreaks(string? text) =>
    (text ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
}
