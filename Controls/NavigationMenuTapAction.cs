namespace CodeSoupCafe.Maui.Controls;

/// <summary>What a tap on a menu link does.</summary>
public enum NavigationMenuTapAction
{
  /// <summary>The link has no content. The item runs its command.</summary>
  None = 0,

  /// <summary>The link's content shows under the strip.</summary>
  Select = 1,

  /// <summary>The selected link was tapped again. The header and the full list show again.</summary>
  Expand = 2,

  /// <summary>The menu does not show content in place. The app shows it somewhere else.</summary>
  RequestContent = 3,
}
