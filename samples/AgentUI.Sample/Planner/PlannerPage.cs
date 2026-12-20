namespace AgentUI.Sample.Planner;

using System.Globalization;
using AgentUI.Sample.Resources.Strings;
using AgentUI.Sample.Showcase;
using CodeSoupCafe.Maui.AgentUI.Catalog.Library;
using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Graphics;
using CodeSoupCafe.Maui.Sharing;
using Microsoft.Extensions.Logging;

/// <summary>A small home planner on the library's controls (spec 020). The menu folds into a strip when the user opens a part of it.</summary>
public sealed class PlannerPage : ShowcasePage
{
  private const string RoomsIconName = "home";
  private const string TasksIconName = "check";
  private const string DatesIconName = "calendarToday";
  private const string SystemIconName = "settings";
  private const string QrFileName = "planner-task-qr.png";
  private const double BannerHeight = 110;

  private readonly PlannerViewModel viewModel;
  private readonly SharePayloadCodec shareCodec;
  private readonly IQrCodeImageFactory qrFactory;
  private readonly ILogger<PlannerPage> logger;
  private bool isLoaded;

  public PlannerPage(PlannerViewModel viewModel, SharePayloadCodec shareCodec, IQrCodeImageFactory qrFactory, ILogger<PlannerPage> logger)
    : base(SampleStrings.PlannerPageTitle)
  {
    this.viewModel = viewModel;
    this.shareCodec = shareCodec;
    this.qrFactory = qrFactory;
    this.logger = logger;

    var actions = new PlannerActions(Run, OpenTaskMenu);
    SetBody(new NavigationMenu
    {
      Header = CreateHeader(),
      BackLink = new NavigationLink(CscIcons.BackArrow, SampleStrings.BackText, new Command(() => { })),
      ShowsContentInPlace = true,
      CanSwipe = false,
      Items =
      [
        ContentLink(RoomsIconName, SampleStrings.PlannerRoomsTitle, () => new RoomsView(viewModel, actions)),
        ContentLink(TasksIconName, SampleStrings.PlannerTasksTitle, () => new TasksView(viewModel, actions)),
        ContentLink(DatesIconName, SampleStrings.PlannerDatesTitle, () => new DatesView(viewModel, actions)),
        new NavigationLink(CscIcons.QrCodeScan, SampleStrings.PlannerScanTitle, new Command(() => Run(ScanAsync))),
      ],
    });
  }

  protected override void OnAppearing()
  {
    base.OnAppearing();
    if (!isLoaded)
    {
      isLoaded = true;
      Run(() => viewModel.LoadAsync());
    }
  }

  private static NavigationLink ContentLink(string iconName, string title, Func<View> createContent) =>
    new(IconSvg.FromMaterialName(iconName), title, new Command(() => { })) { CreateContent = createContent };

  private static View CreateHeader()
  {
    var banner = Banner(SampleStrings.PlannerPageTitle, PlannerIcons.HomeMascot, BannerHeight);
    AppTheme[] themes = [AppTheme.Unspecified, AppTheme.Light, AppTheme.Dark];
    var toggle = SegmentedToggle.Create(
      [
        (IconSvg.FromMaterialName(SystemIconName), SampleStrings.PlannerThemeSystem, () => ChooseTheme(AppTheme.Unspecified)),
        (PlannerIcons.Sun, SampleStrings.PlannerThemeLight, () => ChooseTheme(AppTheme.Light)),
        (CscIcons.Moon, SampleStrings.PlannerThemeDark, () => ChooseTheme(AppTheme.Dark)),
      ],
      Array.IndexOf(themes, ThemePreference.Saved));
    return new VerticalStackLayout { Padding = 12, Spacing = 12, Children = { banner, toggle } };
  }

  private static void ChooseTheme(AppTheme theme)
  {
    if (Application.Current is { } application)
    {
      ThemePreference.Choose(application, theme);
    }
  }

  private void OpenTaskMenu(VisualElement anchor, PlannerTaskItem item) => Overlay.Open(anchor,
  [
    new NavigationLink(IconSvg.FromMaterialName(TasksIconName), item.Task.IsDone ? SampleStrings.PlannerReopenRow : SampleStrings.PlannerDoneRow, new Command(() => Run(() => viewModel.ToggleDoneAsync(item)))),
    new NavigationLink(CscIcons.Share, SampleStrings.RowShare, new Command(() => Run(() => ShareAsync(item)))),
    new NavigationLink(CscIcons.RecycleBin, SampleStrings.RowArchive, new Command(() => Run(() => viewModel.ArchiveAsync(item)))),
  ]);

  private async Task ShareAsync(PlannerTaskItem item)
  {
    var payload = await shareCodec.EncodeAsync(TaskShareCodec.Encode(item.Task), CancellationToken.None);
    var shareText = new ShareFileAction(SampleStrings.PlannerShareTextButton, _ => Share.Default.RequestAsync(new ShareTextRequest($"{item.Title} ({item.DetailText})", item.Title)));
    await ShareQrPopup.ShowAsync(this, new ShareQrRequest(item.Title, item.DetailText, payload, QrFileName, [shareText]), qrFactory, CancellationToken.None);
  }

  // The scanner closes first, so the question shows on this page.
  private async Task ScanAsync()
  {
    SharedContent? content = null;
    var accepted = await QrScannerPage.ScanAsync(Navigation, code =>
    {
      content = shareCodec.TryDecode(code.RawBytes);
      return Task.FromResult(true);
    }, SampleStrings.PlannerScanInstruction);
    if (!accepted)
    {
      return;
    }

    if (content is null || content.TrustStatus == ShareTrustStatus.Tampered
        || TaskShareCodec.TryDecode(content.Body) is not { } task
        || viewModel.Rooms.FirstOrDefault(room => room.Id == task.RoomId) is not { } room)
    {
      await DisplayAlertAsync(SampleStrings.PlannerScanTitle, SampleStrings.PlannerScanNotTask, SampleStrings.OkText);
      return;
    }

    var question = string.Format(CultureInfo.CurrentCulture, SampleStrings.PlannerScanQuestionFormat, task.Title, room.Name);
    if (await DisplayAlertAsync(SampleStrings.PlannerScanTitle, question, SampleStrings.PlannerAddButton, SampleStrings.PlannerCancelButton))
    {
      await viewModel.AddAsync(room, task.Title, task.DueDay);
    }
  }

  private async void Run(Func<Task> change)
  {
    try
    {
      await change();
    }
    catch (Exception exception)
    {
      logger.LogError(exception, "[Planner] A change failed");
      await DisplayAlertAsync(SampleStrings.PlannerPageTitle, SampleStrings.PlannerFailedText, SampleStrings.OkText);
    }
  }
}
