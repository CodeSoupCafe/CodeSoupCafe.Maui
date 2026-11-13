namespace CodeSoupCafe.Maui.Infrastructure.Views.Navigation
{
  using CodeSoupCafe.Maui.Graphics;
  using CodeSoupCafe.Maui.Infrastructure.Extensions;
  using CodeSoupCafe.Maui.Infrastructure.Views.Navigation.Models;
  using CodeSoupCafe.Maui.Infrastructure.Views.Navigation.Types;
  using CodeSoupCafe.Maui.Infrastructure.Views.Selectors;
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;
  using global::Microsoft.Maui.Controls.Xaml;
  using Splat;
  using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;
  using System;
  using System.Collections.Generic;
  using System.ComponentModel;
  using System.IO;
  using System.Reactive.Linq;

  [XamlCompilation(XamlCompilationOptions.Compile)]
  public partial class NavigationIcon : ContentView, INotifyPropertyChanged
  {
    public static readonly BindableProperty IconCodeProperty = BindableProperty.Create(nameof(IconCode), typeof(string), typeof(NavigationIcon));
    public static readonly BindableProperty IconLayoutProperty = BindableProperty.Create(nameof(IconLayout), typeof(StackOrientation), typeof(NavigationIcon), StackOrientation.Vertical);
    public static readonly BindableProperty IconLinkProperty = BindableProperty.Create(nameof(IconLink), typeof(string), typeof(NavigationIcon), propertyChanged: OnIconLinkChanged);
    public static readonly BindableProperty IconSourceProperty = BindableProperty.Create(nameof(IconSource), typeof(Func<Stream>), typeof(NavigationIcon), propertyChanged: OnIconSourceChanged);
    public static readonly BindableProperty IconScaleProperty = BindableProperty.Create(nameof(IconScale), typeof(double), typeof(NavigationIcon), 1d);
    public static readonly BindableProperty IconShowMoreProperty = BindableProperty.Create(nameof(IconShowMore), typeof(bool), typeof(NavigationIcon), propertyChanged: OnIconShowMoreChanged);
    public static readonly BindableProperty IconAlwaysShowTitleProperty = BindableProperty.Create(nameof(IconAlwaysShowTitle), typeof(bool?), typeof(NavigationIcon), propertyChanged: OnIconAlwaysShowTitlePropertyChanged);
    public static readonly BindableProperty IconStyleProperty = BindableProperty.Create(nameof(IconStyle), typeof(LinkIconStyle), typeof(NavigationIcon), LinkIconStyle.NormalIcon, propertyChanged: OnIconStylePropertyChanged);
    public static readonly BindableProperty IconTitleProperty = BindableProperty.Create(nameof(IconTitle), typeof(string), typeof(NavigationIcon));

    private static void OnIconAlwaysShowTitlePropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
      var self = (NavigationIcon)bindable;

      if (newValue is bool newValueCasted &&
        newValueCasted)
      {
        self.ShowIconLabel = newValueCasted;

        return;
      }

      if (self.BindingContext is DynamicTemplateData dynamicData &&
        dynamicData.Value is NavigationLink navLink)
        self.ShowIconLabel = navLink.ForceTitle || true; // || App.Preferences.ShowIconLabels;
    }

    public static readonly BindableProperty IconTitleStyleProperty = BindableProperty.Create(nameof(IconTitleStyle), typeof(LinkTitleStyle), typeof(NavigationIcon), LinkTitleStyle.NormalTitle, propertyChanged: OnTitleStylePropertyChanged);

    private double gridTitleColumn;
    private bool isLinkIcon;
    private bool showIconLabel;
    private bool isLinkIconSvg;

    public NavigationIcon()
    {
      InitializeComponent();

      Resources["IconTitleStyle"] = Application.Current.Resources["NormalTitle"];
      Resources["IconStyle"] = Application.Current.Resources["NormalIcon"];

      _ = Observable
        .FromEventPattern<SKPaintSurfaceEventArgs>(
          h => CanvasViewRef.PaintSurface += h,
          h => CanvasViewRef.PaintSurface -= h)
        .Subscribe(x => { OnCanvasViewPaintSurface(x.Sender, x.EventArgs); });
    }

    public double GridTitleColumn
    {
      get => gridTitleColumn;
      set
      {
        gridTitleColumn = value;
        OnPropertyChanged(nameof(GridTitleColumn));
      }
    }

    public string? IconCode
    {
      get => (string)GetValue(IconCodeProperty);
      set => SetValue(IconCodeProperty, value);
    }

    public StackOrientation? IconLayout
    {
      get => (StackOrientation)GetValue(IconLayoutProperty);
      set => SetValue(IconLayoutProperty, value);
    }

    public string? IconLink
    {
      get => (string?)GetValue(IconLinkProperty);
      set => SetValue(IconLinkProperty, value);
    }

    public Func<Stream>? IconSource
    {
      get => (Func<Stream>?)GetValue(IconSourceProperty);
      set => SetValue(IconSourceProperty, value);
    }

    public double IconScale
    {
      get => (double)GetValue(IconScaleProperty);
      set => SetValue(IconScaleProperty, value);
    }

    public bool IconShowMore
    {
      get => (bool)GetValue(IconShowMoreProperty);
      set => SetValue(IconShowMoreProperty, value);
    }

    public LinkIconStyle IconStyle
    {
      get => (LinkIconStyle)GetValue(IconStyleProperty);
      set => SetValue(IconStyleProperty, value);
    }

    public bool? IconAlwaysShowTitle
    {
      get => (bool?)GetValue(IconAlwaysShowTitleProperty);
      set => SetValue(IconAlwaysShowTitleProperty, value);
    }

    public string? IconTitle
    {
      get => (string?)GetValue(IconTitleProperty);
      set => SetValue(IconTitleProperty, value);
    }

    public LinkTitleStyle IconTitleStyle
    {
      get => (LinkTitleStyle)GetValue(IconTitleStyleProperty);
      set => SetValue(IconTitleStyleProperty, value);
    }

    public bool IsLinkIcon
    {
      get => isLinkIcon;
      set
      {
        isLinkIcon = value;
        OnPropertyChanged(nameof(IsLinkIcon));
      }
    }

    public bool IsLinkIconSvg
    {
      get => isLinkIconSvg;
      set
      {
        isLinkIconSvg = value;
        OnPropertyChanged(nameof(IsLinkIconSvg));
      }
    }

    public bool ShowIconLabel
    {
      get => showIconLabel;
      set
      {
        showIconLabel = value;
        OnPropertyChanged(nameof(ShowIconLabel));
      }
    }

    public void OnCanvasViewPaintSurface(object sender, SKPaintSurfaceEventArgs args)
    {
      if (IconSource == null)
        return;

      try
      {
        SkiaSharp.SKSurface? surface = args.Surface;
        surface.Canvas.Clear();

        using Stream? svgStream = IconSource();

        if (svgStream == null)
          return;

        using var buffer = new MemoryStream();
        svgStream.CopyTo(buffer);
        var picture = SvgPictureCache.GetOrParse(buffer.ToArray());

        if (picture == null)
          return;

        surface.Canvas.MaxScaleCentered(args.Info.Width, args.Info.Height, picture.CullRect, 0, 0, float.Parse(IconScale.ToString()));
        surface.Canvas.DrawPicture(picture);
      }
      catch (Exception ex)
      {
        LogHost.Default.Error(ex, ex.Message);
      }
    }

    protected override void OnBindingContextChanged()
    {
      base.OnBindingContextChanged();

      if (BindingContext is NavigationLink navLink)
      {
        IconStyle = navLink.IconStyle;
        IconTitleStyle = navLink.IconTitleStyle;
        IconCode = navLink.Icon;
        IconScale = navLink.IconScale == 0 ? 1 : navLink.IconScale;
        IconLink = navLink.IconLink;
        IconShowMore = navLink.ShowMore;
        IconLayout = navLink.Layout;
        IconTitle = navLink.Title;
        ShowIconLabel = navLink.ForceTitle;
        IconAlwaysShowTitle = navLink.ForceTitle;
      }
    }

    private static void OnIconLinkChanged(BindableObject bindable, object oldValue, object newValue)
    {
      if (newValue is string newIconLink && !string.IsNullOrWhiteSpace(newIconLink))
      {
        var self = (NavigationIcon)bindable;

        self.IsLinkIcon = true;
      }
    }

    private static void OnIconSourceChanged(BindableObject bindable, object oldValue, object newValue)
    {
      if (newValue != null)
      {
        var self = (NavigationIcon)bindable;

        self.IsLinkIcon = self.IsLinkIconSvg = true;
        self.CanvasViewRef.InvalidateSurface();
      }
    }

    private static void OnIconShowMoreChanged(BindableObject bindable, object oldValue, object newValue)
    {
      if (newValue is bool showMore)
      {
        var self = (NavigationIcon)bindable;

        try
        {
          self.GridTitleColumn = showMore ? 1 : 0;
          //self.Resources["IconTitleStyle"] = Application.Current.Resources["AdjustedTitle"];
        }
        catch (Exception ex)
        {
          LogHost.Default.Error(ex, "IconTitleStyle: AdjustedTitle");
        }
      }
    }

    private static void OnIconStylePropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
      var self = (NavigationIcon)bindable;

      if (newValue is LinkIconStyle iconStyle)
      {
        try
        {
          Device.BeginInvokeOnMainThread(() =>
          {
            self.Resources["IconStyle"] = Application.Current.Resources[iconStyle.ToString()];
          });
        }
        catch (Exception ex)
        {
          LogHost.Default.Error(ex, $"IconStyle: {iconStyle}");
        }
      }
    }

    private static void OnTitleStylePropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
      var self = (NavigationIcon)bindable;

      if (newValue is LinkTitleStyle titleStyle)
      {
        try
        {
          Device.BeginInvokeOnMainThread(() =>
          {
            self.Resources["IconTitleStyle"] = Application.Current.Resources[titleStyle.ToString()];
          });
        }
        catch (Exception ex)
        {
          LogHost.Default.Error(ex, $"IconTitleStyle: {titleStyle}");
        }
      }
    }
  }
}