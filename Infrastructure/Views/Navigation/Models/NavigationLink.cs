namespace CodeSoupCafe.Maui.Infrastructure.Views.Navigation.Models
{
  using CodeSoupCafe.Maui.Infrastructure.Views.Navigation.Types;
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;
  using System;
  using System.IO;
  using System.Windows.Input;

  public partial class NavigationLink : NotifyPropertyChanged
  {
    private ICommand? command;
    private object? commandParameter;
    private string? icon;
    private string? iconLink;
    private double iconScale;
    private LinkIconStyle iconStyle;
    private LinkTitleStyle iconTitleStyle;
    private StackOrientation layout;
    private bool forceTitle;
    private bool showMore;
    private Func<Stream>? iconSource;
    private string? title;

    public ICommand? Command
    {
      get => command;
      set => SetProperty(ref command, value);
    }

    public object? CommandParameter
    {
      get => commandParameter;
      set => SetProperty(ref commandParameter, value);
    }

    public string? Icon
    {
      get => icon;
      set => SetProperty(ref icon, value);
    }

    public string? IconLink
    {
      get => iconLink;
      set => SetProperty(ref iconLink, value);
    }

    public Func<Stream>? IconSource
    {
      get => iconSource;
      set => SetProperty(ref iconSource, value);
    }

    public double IconScale
    {
      get => iconScale;
      set => SetProperty(ref iconScale, value);
    }

    public LinkIconStyle IconStyle
    {
      get => iconStyle;
      set => SetProperty(ref iconStyle, value);
    }

    public LinkTitleStyle IconTitleStyle
    {
      get => iconTitleStyle;
      set => SetProperty(ref iconTitleStyle, value);
    }

    public StackOrientation Layout
    {
      get => layout;
      set => SetProperty(ref layout, value);
    }

    public bool ShowMore
    {
      get => showMore;
      set => SetProperty(ref showMore, value);
    }

    public bool ForceTitle
    {
      get => forceTitle;
      set => SetProperty(ref forceTitle, value);
    }

    public string? Title
    {
      get => title;
      set => SetProperty(ref title, value);
    }

    public NavigationLink Clone() => (NavigationLink)MemberwiseClone();
  }
}