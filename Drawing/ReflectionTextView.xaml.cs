namespace CodeSoupCafe.Maui.Drawing
{
  using CodeSoupCafe.Maui.Infrastructure.Extensions;
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;
  using global::Microsoft.Maui.Controls.Xaml;
  using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;
  using System;
  using System.Reactive.Linq;
  using System.Reactive.Subjects;

  [XamlCompilation(XamlCompilationOptions.Compile)]
  public partial class ReflectionTextView : SKCanvasView
  {
    public static readonly BindableProperty TextAlignmentProperty = BindableProperty.Create(nameof(TextAlignmentProperty), typeof(bool), typeof(ReflectionTextView), propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty TextColorProperty = BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(ReflectionTextView), Colors.WhiteSmoke, propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty TextProperty = BindableProperty.Create(nameof(Text), typeof(string), typeof(ReflectionTextView), propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty HorizontalBlurSizeProperty = BindableProperty.Create(nameof(HorizontalBlurSize), typeof(int), typeof(ReflectionTextView), propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty BlurTextColorProperty = BindableProperty.Create(nameof(BlurTextColor), typeof(Color), typeof(ReflectionTextView), Colors.WhiteSmoke, propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty OverallBlurSizeProperty = BindableProperty.Create(nameof(OverallBlurSize), typeof(float), typeof(ReflectionTextView), propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty BlurSkewXProperty = BindableProperty.Create(nameof(BlurSkewX), typeof(float), typeof(ReflectionTextView), propertyChanged: OnTextPropertyChanged);
    public static readonly BindableProperty TextSizeProperty = BindableProperty.Create(nameof(TextSize), typeof(int), typeof(ReflectionTextView), propertyChanged: OnTextPropertyChanged);

    public readonly Subject<string> RefreshTrigger = new Subject<string>();

    private IDisposable refreshSubscription;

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

    private static void OnTextPropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
      var self = (ReflectionTextView)bindable;
      self.RefreshTrigger.OnNext(null);
    }

    private void OnInvalidateSurface(object sender, SKPaintSurfaceEventArgs e)
    {
      LibraryExtensions.DrawShadowText(Text, TextColor, TextSize, TextAlignment, BlurTextColor, Convert.ToByte(HorizontalBlurSize), OverallBlurSize, BlurSkewX)(sender, e);
    }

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