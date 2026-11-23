namespace AgentUI.Sample.Library;

using System.Globalization;
using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;
using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Graphics;

/// <summary>ActionMenuOverlay: next to a button, at the finger, at a point in a view, and as a short message.</summary>
public sealed class PopoverMenuPage : ShowcasePage
{
  private const double TapAreaHeight = 160;

  private readonly Label result = new();

  public PopoverMenuPage()
    : base(SampleStrings.PopoverPageTitle)
  {
    result.Text = SampleStrings.NothingChosen;
    Overlay.Closed += (_, e) => result.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.MenuClosedFormat, e.Context ?? SampleStrings.NoContext, result.Text);

    var besideButton = new Button { Text = SampleStrings.OpenBesideButton };
    besideButton.Clicked += (_, _) => Overlay.Open(besideButton, Rows(), SampleStrings.ContextButton);

    var messageButton = new Button { Text = SampleStrings.OpenMessageButton };
    messageButton.Clicked += (_, _) => Overlay.OpenMessage(messageButton, SampleStrings.PopoverMessageText, SampleStrings.ContextMessage);

    var tapArea = new Border { HeightRequest = TapAreaHeight, Content = new Label { Text = SampleStrings.TapAreaText, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center } };
    var tap = new TapGestureRecognizer();
    tap.Tapped += (_, e) => Overlay.Open(e, tapArea, Rows(), SampleStrings.ContextFinger);
    tapArea.GestureRecognizers.Add(tap);

    var pointButton = new Button { Text = SampleStrings.OpenAtPointButton };
    pointButton.Clicked += (_, _) => Overlay.Open(new Point(tapArea.Width / 2, tapArea.Height / 2), tapArea, Rows(), SampleStrings.ContextPoint);

    SetSections(
      Section(SampleStrings.PopoverButtonTitle, SampleStrings.PopoverButtonDescription, Wrap(besideButton, messageButton)),
      Section(SampleStrings.PopoverFingerTitle, SampleStrings.PopoverFingerDescription, new VerticalStackLayout { Spacing = 8, Children = { tapArea, pointButton } }),
      result);
  }

  private IReadOnlyList<NavigationLink> Rows() =>
  [
    new(CscIcons.Writing, SampleStrings.RowRename, new Command(() => Choose(SampleStrings.RowRename))),
    new(CscIcons.Share, SampleStrings.RowShare, new Command(() => Choose(SampleStrings.RowShare))),
    new(CscIcons.Pin, SampleStrings.RowPin, new Command(() => Choose(SampleStrings.RowPin))),
    new(CscIcons.RecycleBin, SampleStrings.RowArchive, new Command(() => Choose(SampleStrings.RowArchive))),
  ];

  private void Choose(string row) => result.Text = string.Format(CultureInfo.CurrentCulture, SampleStrings.ChoseFormat, row);
}
