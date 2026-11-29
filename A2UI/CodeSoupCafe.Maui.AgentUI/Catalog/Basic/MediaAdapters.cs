namespace CodeSoupCafe.Maui.AgentUI.Catalog.Basic;

using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Shapes;

/// <summary>A video card: the poster and a play glyph. A tap opens the URL in the system player. An app can register an inline player adapter instead.</summary>
public sealed class VideoAdapter : ComponentAdapter<MediaCardView>
{
  private const double PosterHeight = 180;
  private const double EmptyHeight = 120;

  public override string ComponentName => BasicComponent.Video;

  protected override MediaCardView CreateView(ComponentContext context) => MediaCardView.ForVideo(context);

  protected override void UpdateView(MediaCardView view, ComponentContext context)
  {
    view.Url = context.String(BasicProperty.Url);
    var posterUrl = context.String(BasicProperty.PosterUrl);
    if (posterUrl != view.PosterUrl)
    {
      view.PosterUrl = posterUrl;
      view.Poster.Source = MediaSource.ImageFrom(posterUrl);
    }

    view.Poster.IsVisible = posterUrl is not null;
    view.HeightRequest = posterUrl is null ? EmptyHeight : PosterHeight;
  }
}

/// <summary>An audio row: a play glyph and the description. A tap opens the URL in the system player. An app can register its own player adapter instead.</summary>
public sealed class AudioPlayerAdapter : ComponentAdapter<MediaCardView>
{
  public override string ComponentName => BasicComponent.AudioPlayer;

  protected override MediaCardView CreateView(ComponentContext context) => MediaCardView.ForAudio(context);

  protected override void UpdateView(MediaCardView view, ComponentContext context)
  {
    view.Url = context.String(BasicProperty.Url);
    view.Caption.Text = context.String(BasicProperty.Description) ?? FileNameOf(view.Url);
  }

  private static string? FileNameOf(string? url) =>
    Uri.TryCreate(url, UriKind.Absolute, out var uri) ? System.IO.Path.GetFileName(uri.LocalPath) : url;
}

/// <summary>The card that Video and AudioPlayer share. It is activatable, so a Modal can open from it.</summary>
public sealed class MediaCardView : Border, IActivatableView
{
  private const double PlayButtonSize = 48;
  private const float PlayButtonTint = 0.6f;

  private MediaCardView()
  {
    StrokeThickness = 1;
    StrokeShape = new RoundRectangle { CornerRadius = BasicTheme.CardCornerRadius };
    this.SetAppTheme<Brush>(StrokeProperty, new SolidColorBrush(BasicTheme.OutlineLight), new SolidColorBrush(BasicTheme.OutlineDark));
    this.SetAppThemeColor(BackgroundColorProperty, BasicTheme.PlaceholderLight, BasicTheme.PlaceholderDark);
  }

  public event EventHandler? Activated;

  public string? Url { get; set; }

  public string? PosterUrl { get; set; }

  public Image Poster { get; } = new() { Aspect = Aspect.AspectFill };

  public Label Caption { get; } = new() { VerticalOptions = LayoutOptions.Center };

  public static MediaCardView ForVideo(ComponentContext context)
  {
    var card = new MediaCardView();
    var playButton = new Border
    {
      WidthRequest = PlayButtonSize,
      HeightRequest = PlayButtonSize,
      StrokeThickness = 0,
      StrokeShape = new Ellipse(),
      BackgroundColor = Colors.Black.WithAlpha(PlayButtonTint),
      HorizontalOptions = LayoutOptions.Center,
      VerticalOptions = LayoutOptions.Center,
      Content = WhiteGlyph(),
    };
    var layers = new Grid();
    layers.Children.Add(card.Poster);
    layers.Children.Add(playButton);
    card.Content = layers;
    card.HookTap(context);
    return card;
  }

  public static MediaCardView ForAudio(ComponentContext context)
  {
    var card = new MediaCardView { Padding = new Thickness(BasicTheme.CardPadding, BasicTheme.Spacing) };
    var row = new HorizontalStackLayout { Spacing = BasicTheme.Spacing };
    row.Children.Add(IconPath.CreateMaterial(BasicIconName.Play));
    row.Children.Add(card.Caption);
    card.Content = row;
    card.HookTap(context);
    return card;
  }

  private static View WhiteGlyph()
  {
    var glyph = IconPath.CreateMaterial(BasicIconName.Play);
    glyph.HorizontalOptions = LayoutOptions.Center;
    glyph.Fill = new SolidColorBrush(Colors.White);
    return glyph;
  }

  private void HookTap(ComponentContext context)
  {
    var tap = new TapGestureRecognizer();
    tap.Tapped += async (_, _) =>
    {
      Activated?.Invoke(this, EventArgs.Empty);
      await OpenAsync(context);
    };
    GestureRecognizers.Add(tap);
  }

  private async Task OpenAsync(ComponentContext context)
  {
    // The URL comes from the agent, so only web media opens; tel, sms, intent, or file links never reach the system.
    if (!MediaSource.TryGetWebUri(Url, out var uri))
    {
      context.Logger.LogWarning("[A2UI] Media {ComponentId} has no http or https URL to open", context.Node.Id);
      return;
    }

    try
    {
      await Launcher.Default.OpenAsync(uri);
    }
    catch (Exception exception)
    {
      context.Logger.LogError(exception, "[A2UI] The system could not open the media of {ComponentId}", context.Node.Id);
    }
  }
}

/// <summary>The 18 components of the A2UI v1.0 basic catalog on stock MAUI controls.</summary>
public static class BasicCatalog
{
  public static IReadOnlyList<IComponentAdapter> CreateAdapters() =>
  [
    new TextAdapter(), new ImageAdapter(), new IconAdapter(), new VideoAdapter(), new AudioPlayerAdapter(),
    new RowAdapter(), new ColumnAdapter(), new ListAdapter(), new CardAdapter(), new TabsAdapter(), new ModalAdapter(), new DividerAdapter(),
    new ButtonAdapter(), new CheckBoxAdapter(), new TextFieldAdapter(), new DateTimeInputAdapter(), new ChoicePickerAdapter(), new SliderAdapter(),
  ];

  /// <summary>Registers the basic catalog. An app registers its own adapters after this call to replace any of them.</summary>
  public static IComponentAdapterRegistry AddBasicCatalog(this IComponentAdapterRegistry registry, string catalogId = A2UIConstants.BasicCatalogId)
  {
    ArgumentNullException.ThrowIfNull(registry);
    foreach (var adapter in CreateAdapters())
    {
      registry.Register(catalogId, adapter);
    }

    return registry;
  }
}
