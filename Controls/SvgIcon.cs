namespace CodeSoupCafe.Maui.Controls;

using CodeSoupCafe.Maui.Graphics;
using CodeSoupCafe.Maui.Graphics.Vector;
using Microsoft.Extensions.Logging;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

/// <summary>Draws a library or app-package SVG at the view's real pixel size. The parse is cached by content hash; the tint is a color filter at draw time.</summary>
public class SvgIcon : SKCanvasView
{
  public static readonly BindableProperty SourceProperty = BindableProperty.Create(
    nameof(Source),
    typeof(string),
    typeof(SvgIcon),
    propertyChanged: (bindable, _, _) => ((SvgIcon)bindable).LoadSource());

  public static readonly BindableProperty TintColorProperty = BindableProperty.Create(
    nameof(TintColor),
    typeof(Color),
    typeof(SvgIcon),
    propertyChanged: (bindable, _, _) => ((SvgIcon)bindable).InvalidateSurface());

  public static readonly BindableProperty IconSizeProperty = BindableProperty.Create(
    nameof(IconSize),
    typeof(double),
    typeof(SvgIcon),
    24.0,
    propertyChanged: (bindable, _, _) => ((SvgIcon)bindable).ApplyIconSize());

  private SKPicture? picture;
  private int loadVersion;

  public SvgIcon()
  {
    ApplyIconSize();
    Loaded += OnLoaded;
  }

  /// <summary>A CscIcons constant, an SVG file name in the app package, or inline SVG markup.</summary>
  public string? Source
  {
    get => (string?)GetValue(SourceProperty);
    set => SetValue(SourceProperty, value);
  }

  public Color? TintColor
  {
    get => (Color?)GetValue(TintColorProperty);
    set => SetValue(TintColorProperty, value);
  }

  public double IconSize
  {
    get => (double)GetValue(IconSizeProperty);
    set => SetValue(IconSizeProperty, value);
  }

  protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
  {
    base.OnPaintSurface(e);
    var canvas = e.Surface.Canvas;
    canvas.Clear(SKColors.Transparent);
    if (picture is null || picture.CullRect.Width <= 0 || picture.CullRect.Height <= 0)
    {
      return;
    }

    var fit = FitMatrix.MaxScaleCentered(e.Info.Width, e.Info.Height, picture.CullRect);
    using var tintFilter = TintColor is { } tint ? SKColorFilter.CreateBlendMode(tint.ToSKColor(), SKBlendMode.SrcIn) : null;
    using var paint = tintFilter is null ? null : new SKPaint { ColorFilter = tintFilter };
    canvas.Save();
    canvas.SetMatrix(canvas.TotalMatrix.PreConcat(fit));
    canvas.DrawPicture(picture, paint);
    canvas.Restore();
  }

  // WinUI frees the canvas bitmap on unload and redraws only on a size or DPI change, so a load must redraw.
  private void OnLoaded(object? sender, EventArgs e) => InvalidateSurface();

  private void ApplyIconSize()
  {
    WidthRequest = IconSize;
    HeightRequest = IconSize;
  }

  // A newer Source wins: a load that finishes late is dropped. Every failure is caught and logged.
  private async void LoadSource()
  {
    var version = ++loadVersion;
    var path = Source;
    picture = null;
    InvalidateSurface();
    if (string.IsNullOrWhiteSpace(path))
    {
      return;
    }

    try
    {
      var loaded = await Task.Run(() => LoadPictureAsync(path));
      if (version != loadVersion)
      {
        return;
      }

      if (loaded is null)
      {
        Logger?.LogError("[SvgIcon] {Path} has nothing to draw", Describe(path));
        return;
      }

      picture = loaded;
      InvalidateSurface();
    }
    catch (Exception exception)
    {
      Logger?.LogError(exception, "[SvgIcon] Failed to load {Path}", Describe(path));
    }
  }

  internal static async Task<SKPicture?> LoadPictureAsync(string path)
  {
    if (InlineSvgSourceForm.IsMarkup(path))
    {
      return SvgPictureCache.GetOrParse(System.Text.Encoding.UTF8.GetBytes(path));
    }

    await using var stream = CscIcons.IsLibraryIcon(path) ? CscIcons.Open(path) : await FileSystem.OpenAppPackageFileAsync(path);
    using var memory = new MemoryStream();
    await stream.CopyToAsync(memory);
    return SvgPictureCache.GetOrParse(memory.ToArray());
  }

  // Inline markup can be long, so the log names only its length.
  private static string Describe(string path) => InlineSvgSourceForm.IsMarkup(path) ? $"inline SVG of {path.Length} characters" : path;

  private static ILogger<SvgIcon>? Logger => IPlatformApplication.Current?.Services?.GetService<ILogger<SvgIcon>>();
}
