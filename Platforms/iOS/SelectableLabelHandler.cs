namespace CodeSoupCafe.Maui.Platforms.iOS;

using System.Diagnostics;
using System.Runtime.Versioning;
using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Graphics;
using CoreGraphics;
using Foundation;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Platform;
using Microsoft.Maui.Handlers;
using UIKit;

/// <summary>A <see cref="SelectableLabel"/> on iOS: a read-only, non-scrolling UITextView, so a long press selects across lines. With an app menu, the app rows join the native edit menu, ahead of Look Up, Translate and Share.</summary>
public sealed class SelectableLabelHandler : ViewHandler<SelectableLabel, UITextView>
{
  public static readonly IPropertyMapper<SelectableLabel, SelectableLabelHandler> Mapper = new PropertyMapper<SelectableLabel, SelectableLabelHandler>(ViewMapper)
  {
    [nameof(Label.Text)] = MapText,
    [nameof(Label.FormattedText)] = MapText,
    [nameof(Label.TextColor)] = MapText,
    [nameof(Label.FontFamily)] = MapText,
    [nameof(Label.FontSize)] = MapText,
    [nameof(Label.FontAttributes)] = MapText,
    [nameof(Label.FontAutoScalingEnabled)] = MapText,
    [nameof(Label.LineHeight)] = MapText,
    [nameof(Label.CharacterSpacing)] = MapText,
    [nameof(Label.TextDecorations)] = MapText,
    [nameof(Label.TextTransform)] = MapText,
    [nameof(Label.HorizontalTextAlignment)] = MapText,
    [nameof(Label.Padding)] = MapPadding,
    [nameof(Label.MaxLines)] = MapLines,
    [nameof(Label.LineBreakMode)] = MapLines,
    [nameof(SelectableLabel.IsTextSelectable)] = MapIsTextSelectable,
    [nameof(SelectableLabel.PillLabels)] = MapPills,
    [nameof(SelectableLabel.PillColor)] = MapPills,
    [nameof(SelectableLabel.PillTextColor)] = MapPills,
  };

  private static readonly NSString EditMenuConfigurationIdentifier = new("com.codesoupcafe.maui.selection.edit-menu");

  private SelectionDelegate? selectionDelegate;

  public SelectableLabelHandler()
    : base(Mapper)
  {
  }

  protected override UITextView CreatePlatformView() => new LabelTextView();

  protected override void ConnectHandler(UITextView platformView)
  {
    base.ConnectHandler(platformView);
    selectionDelegate = new SelectionDelegate(VirtualView, SelectableLabel.HasSelectionMenu(MauiContext?.Services));
    platformView.Delegate = selectionDelegate;
    VirtualView.ClearSelectionRequested += OnClearSelectionRequested;
    VirtualView.SelectAllRequested += OnSelectAllRequested;
    VirtualView.NativeMenuRequested += OnNativeMenuRequested;
  }

  // Any handler change retires this text view, so nothing may keep the label and the view alive.
  protected override void DisconnectHandler(UITextView platformView)
  {
    VirtualView.ClearSelectionRequested -= OnClearSelectionRequested;
    VirtualView.SelectAllRequested -= OnSelectAllRequested;
    VirtualView.NativeMenuRequested -= OnNativeMenuRequested;
    platformView.Delegate = null!;
    TextPillLabelPresenter.Disconnect(platformView);
    selectionDelegate?.Dispose();
    selectionDelegate = null;
    base.DisconnectHandler(platformView);
  }

  // The label's spans, or its plain text as one span, drawn with the label's font, color, line height and alignment.
  private static void MapText(SelectableLabelHandler handler, SelectableLabel label)
  {
    var fontManager = handler.MauiContext!.Services.GetRequiredService<IFontManager>();
    var formattedText = label.FormattedText ?? new FormattedString
    {
      Spans = { new Span { Text = label.Text ?? string.Empty, CharacterSpacing = label.CharacterSpacing, TextDecorations = label.TextDecorations } },
    };
    var text = new NSMutableAttributedString(formattedText.ToNSAttributedString(
      fontManager,
      label.LineHeight,
      label.HorizontalTextAlignment,
      ((ITextStyle)label).Font,
      label.TextColor,
      label.TextTransform));

    // A span with no color takes the system label color, so dark mode reads as a UILabel does.
    text.EnumerateAttribute(UIStringAttributeKey.ForegroundColor, new NSRange(0, text.Length), 0, (NSObject value, NSRange range, ref bool stop) =>
    {
      if (value is null)
      {
        text.AddAttribute(UIStringAttributeKey.ForegroundColor, UIColor.Label, range);
      }
    });
    handler.PlatformView.AttributedText = text;
  }

  private static void MapPadding(SelectableLabelHandler handler, SelectableLabel label)
  {
    var padding = label.Padding;
    handler.PlatformView.TextContainerInset = new UIEdgeInsets((nfloat)padding.Top, (nfloat)padding.Left, (nfloat)padding.Bottom, (nfloat)padding.Right);
  }

  // As on a UILabel: a truncation or no-wrap mode shows one line unless MaxLines says how many.
  private static void MapLines(SelectableLabelHandler handler, SelectableLabel label)
  {
    var isSingleLineMode = label.LineBreakMode is LineBreakMode.NoWrap or LineBreakMode.HeadTruncation or LineBreakMode.MiddleTruncation or LineBreakMode.TailTruncation;
    var container = handler.PlatformView.TextContainer;
    container.MaximumNumberOfLines = (nuint)(label.MaxLines > 0 ? label.MaxLines : isSingleLineMode ? 1 : 0);
    container.LineBreakMode = label.LineBreakMode switch
    {
      LineBreakMode.NoWrap => UILineBreakMode.Clip,
      LineBreakMode.CharacterWrap => UILineBreakMode.CharacterWrap,
      LineBreakMode.HeadTruncation => UILineBreakMode.HeadTruncation,
      LineBreakMode.MiddleTruncation => UILineBreakMode.MiddleTruncation,
      LineBreakMode.TailTruncation => UILineBreakMode.TailTruncation,
      _ => UILineBreakMode.WordWrap,
    };
  }

  // Off, the view takes no touch, so a tap on the text reaches the row behind it. A pill in the text needs the touch for its own tap.
  private static void MapIsTextSelectable(SelectableLabelHandler handler, SelectableLabel label)
  {
    handler.PlatformView.Selectable = label.IsTextSelectable;
    handler.PlatformView.UserInteractionEnabled = TakesTouches(label, TextPillLabelPresenter.HasPills(handler.PlatformView));
  }

  internal static bool TakesTouches(SelectableLabel label, bool showsPills) =>
    label.IsTextSelectable || label.GestureRecognizers.Count > 0 || showsPills;

  private static void MapPills(SelectableLabelHandler handler, SelectableLabel label) => TextPillLabelPresenter.Map(handler.PlatformView, label);

  private void OnClearSelectionRequested(object? sender, EventArgs e)
  {
    if (PlatformView.SelectedRange.Length > 0)
    {
      PlatformView.SelectedRange = new NSRange(0, 0);
    }
  }

  // The native select all keeps the handles; the edit menu then shows for the new range.
  private void OnSelectAllRequested(object? sender, EventArgs e)
  {
    PlatformView.SelectAll(PlatformView);
    VirtualView.Dispatcher.Dispatch(PresentEditMenu);
  }

  private void OnNativeMenuRequested(object? sender, EventArgs e) => PresentEditMenu();

  // The text view's own edit menu, shown again at the selection end.
  private void PresentEditMenu()
  {
    if (!OperatingSystem.IsIOSVersionAtLeast(16) || PlatformView is not { } textView || textView.SelectedRange.Length == 0)
    {
      return;
    }

    if (textView.Interactions.OfType<UIEditMenuInteraction>().FirstOrDefault() is not { } interaction)
    {
      SelectableLabel.Logger?.LogWarning("SelectableLabelHandler: the text view has no edit menu interaction, so the menu cannot show again");
      return;
    }

    var end = SelectionEndPosition(textView);
    interaction.PresentEditMenu(UIEditMenuConfiguration.Create(EditMenuConfigurationIdentifier, new CGPoint(end.X, end.Y)));
  }

  // Under the selection end, in the text view's points, which are the label's units.
  internal static Point SelectionEndPosition(UITextView textView)
  {
    if (textView.SelectedTextRange is not { } range)
    {
      return new Point(textView.Bounds.Width, textView.Bounds.Height);
    }

    var caret = textView.GetCaretRectForPosition(range.End);
    return new Point(caret.X, caret.Y + caret.Height);
  }

  /// <summary>Reads like a UILabel: no editing, no scrolling, no insets, and it hugs its longest line.</summary>
  private sealed class LabelTextView : UITextView
  {
    public LabelTextView()
    {
      Editable = false;
      ScrollEnabled = false;
      BackgroundColor = UIColor.Clear;
      TextContainerInset = UIEdgeInsets.Zero;
      TextContainer.LineFragmentPadding = 0;
      DataDetectorTypes = UIDataDetectorType.None;
    }

    // A text view fits to the whole width it gets; a label is as wide as its longest line. Empty text takes no space, as on a label.
    public override CGSize SizeThatFits(CGSize size)
    {
      if (AttributedText is not { Length: > 0 } text)
      {
        return CGSize.Empty;
      }

      var fitted = base.SizeThatFits(size);
      var inset = TextContainerInset;
      var textWidth = size.Width - inset.Left - inset.Right;
      var bounds = text.GetBoundingRect(new CGSize(textWidth, nfloat.MaxValue), NSStringDrawingOptions.UsesLineFragmentOrigin | NSStringDrawingOptions.UsesFontLeading, null);
      var width = (nfloat)Math.Ceiling(bounds.Width + TextPillLabelPresenter.ExtraWidth(this)) + inset.Left + inset.Right;
      return new CGSize(nfloat.Min(fitted.Width, width), fitted.Height);
    }
  }

  /// <summary>Reports the selection end and builds the edit menu: the app rows first, then the system actions except the standard edit group, which the app rows replace.</summary>
  private sealed class SelectionDelegate(SelectableLabel label, bool hasSelectionMenu) : UITextViewDelegate
  {
    // The identifier property read as raw text: a menu UIKit adds in a later iOS has no UIMenuIdentifier value.
    private static readonly NSString IdentifierKey = new("identifier");
    private readonly WeakReference<SelectableLabel> labelReference = new(label);
    private NSRange lastRange;

    // A changed range drops the bubble; the native menu shows for the new range by itself.
    public override void SelectionChanged(UITextView textView)
    {
      if (!labelReference.TryGetTarget(out var label))
      {
        return;
      }

      var range = textView.SelectedRange;
      if (range.Length == 0)
      {
        lastRange = range;
        label.RaiseSelectionCleared();
        return;
      }

      if (range.Location != lastRange.Location || range.Length != lastRange.Length)
      {
        lastRange = range;
        label.HideSelectionBubble();
      }
    }

    [SupportedOSPlatform("ios16.0")]
    public override void WillPresentEditMenu(UITextView textView, IUIEditMenuInteractionAnimating animator)
    {
      if (labelReference.TryGetTarget(out var label))
      {
        label.HideSelectionBubble();
      }
    }

    // Only the selected range crosses into managed memory; the text after it is read on a tap.
    [SupportedOSPlatform("ios16.0")]
    public override UIMenu? GetEditMenuForText(UITextView textView, NSRange range, UIMenuElement[] suggestedActions)
    {
      if (!hasSelectionMenu || range.Length == 0 || !labelReference.TryGetTarget(out var label) || SelectableLabel.SelectionMenu is not { } selectionMenu)
      {
        return null;
      }

      var started = Stopwatch.GetTimestamp();
      var selectedText = textView.AttributedText.Substring(range.Location, range.Length).Value;
      var selection = label.CreateSelection(selectedText, (int)range.Location);
      var appRows = selectionMenu.Build(selection).Select(row => MenuElementFor(row, label, textView)).ToArray();
      var standardEdit = UIMenuIdentifier.StandardEdit.GetConstant();
      var systemActions = suggestedActions.Where(action => action is not UIMenu group || !Equals(group.ValueForKey(IdentifierKey), standardEdit));
      var menu = UIMenu.Create([UIMenu.Create(string.Empty, null, UIMenuIdentifier.None, UIMenuOptions.DisplayInline, appRows), .. systemActions]);
      SelectableLabel.Logger?.LogInformation(
        "SelectableLabelHandler: the edit menu built in {Milliseconds:F1} ms for {SelectedLength} selected characters",
        Stopwatch.GetElapsedTime(started).TotalMilliseconds,
        selectedText.Length);
      return menu;
    }

    private static UIMenuElement MenuElementFor(NavigationLink row, SelectableLabel label, UITextView textView)
    {
      var title = row.Title ?? string.Empty;
      var image = ImageFor(row.IconSource);
      if (row.HasChildren)
      {
        return UIMenu.Create(title, row.Children!.Select(child => MenuElementFor(child, label, textView)).ToArray());
      }

      var action = UIAction.Create(title, image, row.AutomationId ?? title, _ => label.RunSelectionRow(row, () => SelectionEndPosition(textView)));
      if (!row.CanRun())
      {
        action.Attributes = UIMenuElementAttributes.Disabled;
      }

      return action;
    }

    // An app SVG ships as a PNG of the same name; a library icon has no bundle image.
    private static UIImage? ImageFor(string? iconSource) =>
      string.IsNullOrEmpty(iconSource) || CscIcons.IsLibraryIcon(iconSource)
        ? null
        : UIImage.FromBundle(Path.GetFileNameWithoutExtension(iconSource))?.ImageWithRenderingMode(UIImageRenderingMode.AlwaysTemplate);
  }
}
