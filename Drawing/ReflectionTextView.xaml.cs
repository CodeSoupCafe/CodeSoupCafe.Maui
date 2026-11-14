namespace CodeSoupCafe.Maui.Drawing
{
  using CodeSoupCafe.Maui.Controls;
  using global::Microsoft.Extensions.Logging;
  using global::Microsoft.Maui;
  using global::Microsoft.Maui.Controls;
  using global::Microsoft.Maui.Graphics;
  using global::Microsoft.Maui.Controls.Xaml;
  using SkiaSharp;
  using SkiaSharp.Views.Maui;
  using SkiaSharp.Views.Maui.Controls;
  using System;
  using ReactiveUI.Primitives;
  using ReactiveUI.Primitives.Signals;

  [XamlCompilation(XamlCompilationOptions.Compile)]
  public partial class ReflectionTextView : SKCanvasView
  {
    // The defaults come first: static fields start in source order, and the properties below read them.
    public const double DefaultTextSlideDistance = 24;
    public static readonly uint DefaultIntroLength = (uint)Constants.ReactiveTiming.ReflectionIntroDuration.TotalMilliseconds;

    public static readonly BindableProperty TextAlignmentProperty = BindableProperty.Create(nameof(TextAlignmentProperty), typeof(bool), typeof(ReflectionTextView), propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(ReflectionTextView), Colors.WhiteSmoke, propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty TextProperty = BindableProperty.Create(nameof(Text), typeof(string), typeof(ReflectionTextView), propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty HorizontalBlurSizeProperty = BindableProperty.Create(nameof(HorizontalBlurSize), typeof(int), typeof(ReflectionTextView), propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty BlurTextColorProperty = BindableProperty.Create(nameof(BlurTextColor), typeof(Color), typeof(ReflectionTextView), Colors.WhiteSmoke, propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty OverallBlurSizeProperty = BindableProperty.Create(nameof(OverallBlurSize), typeof(float), typeof(ReflectionTextView), propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty BlurSkewXProperty = BindableProperty.Create(nameof(BlurSkewX), typeof(float), typeof(ReflectionTextView), propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty TextSizeProperty = BindableProperty.Create(nameof(TextSize), typeof(int), typeof(ReflectionTextView), propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty MascotSourceProperty = BindableProperty.Create(nameof(MascotSource), typeof(string), typeof(ReflectionTextView), propertyChanged: (bindable, _, _) => ((ReflectionTextView)bindable).LoadMascot());
    public static readonly BindableProperty WaitsForIntroProperty = BindableProperty.Create(nameof(WaitsForIntro), typeof(bool), typeof(ReflectionTextView), false, propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty TextSlideDistanceProperty = BindableProperty.Create(nameof(TextSlideDistance), typeof(double), typeof(ReflectionTextView), DefaultTextSlideDistance, propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty IntroLengthProperty = BindableProperty.Create(nameof(IntroLength), typeof(uint), typeof(ReflectionTextView), DefaultIntroLength);

    private const string IntroAnimationName = nameof(ReflectionTextView) + nameof(PlayIntro);

    public readonly Signal<string> RefreshTrigger = new Signal<string>();

    private IDisposable refreshSubscription;
    private SKPicture? mascot;
    private int mascotLoadVersion;
    private float introProgress = 1;
    private bool introStarted;

    public ReflectionTextView()
    {
      InitializeComponent();

      PaintSurface += OnInvalidateSurface;

      SetObservable();
    }

    public IObservable<string> RefreshTriggered => RefreshTrigger.AsObservable();

    public string Text
    {
      get => (string)GetValue(TextProperty);
      set => SetValue(TextProperty, value);
    }

    public bool TextAlignment
    {
      get => (bool)GetValue(TextAlignmentProperty);
      set => SetValue(TextAlignmentProperty, value);
    }

    public Color TextColor
    {
      get => (Color)GetValue(TextColorProperty);
      set => SetValue(TextColorProperty, value);
    }

    public int HorizontalBlurSize
    {
      get => (int)GetValue(HorizontalBlurSizeProperty);
      set => SetValue(HorizontalBlurSizeProperty, value);
    }

    public float OverallBlurSize
    {
      get => (float)GetValue(OverallBlurSizeProperty);
      set => SetValue(OverallBlurSizeProperty, value);
    }

    public float BlurSkewX
    {
      get => (float)GetValue(BlurSkewXProperty);
      set => SetValue(BlurSkewXProperty, value);
    }

    public int TextSize
    {
      get => (int)GetValue(TextSizeProperty);
      set => SetValue(TextSizeProperty, value);
    }

    public Color BlurTextColor
    {
      get => (Color)GetValue(BlurTextColorProperty);
      set => SetValue(BlurTextColorProperty, value);
    }

    /// <summary>A CscIcons constant, or an SVG file name in the app package. The mascot stands left of the text.</summary>
    public string? MascotSource
    {
      get => (string?)GetValue(MascotSourceProperty);
      set => SetValue(MascotSourceProperty, value);
    }

    /// <summary>True keeps the view empty (the first intro frame) until PlayIntro runs, so the intro never starts from a drawn header.</summary>
    public bool WaitsForIntro
    {
      get => (bool)GetValue(WaitsForIntroProperty);
      set => SetValue(WaitsForIntroProperty, value);
    }

    /// <summary>How far left of its place the text starts the intro, in device-independent units. It slides right as it fades in. 0 keeps it still.</summary>
    public double TextSlideDistance
    {
      get => (double)GetValue(TextSlideDistanceProperty);
      set => SetValue(TextSlideDistanceProperty, value);
    }

    /// <summary>The intro length in milliseconds.</summary>
    public uint IntroLength
    {
      get => (uint)GetValue(IntroLengthProperty);
      set => SetValue(IntroLengthProperty, value);
    }

    /// <summary>Fades the mascot and the text in with a white glow, slides the text right, then reveals the reflection from the surface down.</summary>
    public void PlayIntro()
    {
      this.AbortAnimation(IntroAnimationName);
      introStarted = true;
      introProgress = 0;
      InvalidateSurface();
      this.Animate(
        IntroAnimationName,
        progress =>
        {
          introProgress = (float)progress;
          InvalidateSurface();
        },
        length: IntroLength,
        easing: Easing.Linear,
        finished: (_, _) =>
        {
          introProgress = 1;
          InvalidateSurface();
        });
    }

    private static void OnTextPropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
      var self = (ReflectionTextView)bindable;
      self.RefreshTrigger.OnNext(null);
    }

    private void OnInvalidateSurface(object sender, SKPaintSurfaceEventArgs e)
    {
      // The canvas draws in pixels, so the slide scales by pixels per device-independent unit.
      var pixelsPerUnit = Width > 0 ? (float)(e.Info.Width / Width) : 1f;
      var style = new ReflectionBannerStyle(Text, TextColor.ToSKColor(), TextSize, TextAlignment, BlurTextColor.ToSKColor(), Convert.ToByte(HorizontalBlurSize), OverallBlurSize, BlurSkewX, (float)TextSlideDistance * pixelsPerUnit);
      var progress = WaitsForIntro && !introStarted ? 0 : introProgress;
      ReflectionBannerRenderer.Draw(e.Surface.Canvas, e.Info, style, mascot, progress);
    }

    // A newer MascotSource wins: a load that finishes late is dropped. Every failure is caught and logged.
    private async void LoadMascot()
    {
      var version = ++mascotLoadVersion;
      var source = MascotSource;
      mascot = null;
      InvalidateSurface();
      if (string.IsNullOrWhiteSpace(source))
      {
        return;
      }

      try
      {
        var loaded = await Task.Run(() => SvgIcon.LoadPictureAsync(source));
        if (version != mascotLoadVersion)
        {
          return;
        }

        if (loaded is null)
        {
          Logger?.LogError("[ReflectionTextView] {Source} has nothing to draw", source);
          return;
        }

        mascot = loaded;
        InvalidateSurface();
      }
      catch (Exception exception)
      {
        Logger?.LogError(exception, "[ReflectionTextView] Failed to load {Source}", source);
      }
    }

    private static ILogger<ReflectionTextView>? Logger => IPlatformApplication.Current?.Services?.GetService<ILogger<ReflectionTextView>>();

    private void SetObservable()
    {
      if (refreshSubscription != null)
        return;

      refreshSubscription = RefreshTriggered
        .Throttle(Constants.ReactiveTiming.ReflectionTextDelay)
        .Subscribe(x =>
        {
          Device.BeginInvokeOnMainThread(() =>
          {
            InvalidateSurface();
          });
        });
    }
  }
}
