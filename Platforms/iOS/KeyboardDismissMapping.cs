namespace CodeSoupCafe.Maui.Platforms.iOS;

using CoreGraphics;
using Microsoft.Maui.Handlers;
using UIKit;

/// <summary>
/// The iPhone keyboard has no hide key, and a numeric or multiline keyboard has no return key that closes it.
/// Every Entry, Editor and SearchBar gets a bar above the keyboard with a hide button, and a drag down in a scroll area pulls the keyboard away.
/// </summary>
public static class KeyboardDismissMapping
{
  // A name, not a property: it runs once at handler connect.
  private const string MappingKey = "CodeSoupCafe.KeyboardDismiss";
  private const string HideKeyboardSymbol = "keyboard.chevron.compact.down";
  private const double BarHeight = 44;

  public static void Register()
  {
    EntryHandler.Mapper.AppendToMapping(MappingKey, (handler, _) => AttachHideBar(handler.PlatformView));
    EditorHandler.Mapper.AppendToMapping(MappingKey, (handler, _) => AttachHideBar(handler.PlatformView));
    // The search text field is the first responder, so the bar goes on it, not on the search bar.
    SearchBarHandler.Mapper.AppendToMapping(MappingKey, (handler, _) => AttachHideBar(handler.PlatformView.SearchTextField));

    // Any list or scroll area. An Editor is a scroll view too, but a drag inside it scrolls its text, so it keeps the keyboard.
    ViewHandler.ViewMapper.AppendToMapping(MappingKey, (handler, _) =>
    {
      if (handler.PlatformView is UIScrollView scrollView and not UITextView)
      {
        scrollView.KeyboardDismissMode = UIScrollViewKeyboardDismissMode.Interactive;
      }
    });
  }

  private static void AttachHideBar(UIView inputView)
  {
    switch (inputView)
    {
      case UITextField { InputAccessoryView: null } textField:
        textField.InputAccessoryView = CreateHideBar(textField);
        break;
      case UITextView { InputAccessoryView: null } textView:
        textView.InputAccessoryView = CreateHideBar(textView);
        break;
    }
  }

  private static UIToolbar CreateHideBar(UIView inputView)
  {
    // The bar lives on the view, so its button must not hold the view: a strong capture is a native-to-managed cycle that never frees.
    var weakInput = new WeakReference<UIView>(inputView);
    void Hide(object? sender, EventArgs e)
    {
      if (weakInput.TryGetTarget(out var target))
      {
        target.EndEditing(true);
      }
    }

    var image = UIImage.GetSystemImage(HideKeyboardSymbol);
    var hideButton = image is null
      ? new UIBarButtonItem(UIBarButtonSystemItem.Done, Hide)
      : new UIBarButtonItem(image, UIBarButtonItemStyle.Plain, Hide);
    hideButton.AccessibilityLabel = "Hide keyboard";

    // A zero-width accessory bar breaks its own layout constraints, so it starts at the screen width.
    var toolbar = new UIToolbar(new CGRect(0, 0, UIScreen.MainScreen.Bounds.Width, BarHeight))
    {
      AutoresizingMask = UIViewAutoresizing.FlexibleWidth,
    };
    toolbar.SetItems([new UIBarButtonItem(UIBarButtonSystemItem.FlexibleSpace), hideButton], false);
    toolbar.SizeToFit();
    return toolbar;
  }
}
