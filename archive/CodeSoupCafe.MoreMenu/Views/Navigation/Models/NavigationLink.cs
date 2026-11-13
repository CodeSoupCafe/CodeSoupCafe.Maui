namespace CodeSoupCafe.MoreMenu.Views.Navigation.Models
{
  using System;
  using System.IO;
  using System.Windows.Input;

  public class NavigationLink
  {
    public ICommand? Command { get; set; }
    public object? CommandParameter { get; set; }
    public string? Icon { get; set; }
    public string? IconLink { get; set; }
    public Func<Stream>? IconSource { get; set; }
    public double IconScale { get; set; }
    public object IconStyle { get; set; }
    public object IconTitleStyle { get; set; }
    public object Layout { get; set; }
    public bool ShowMore { get; set; }
    public bool ForceTitle { get; set; }
    public string? Title { get; set; }

    public NavigationLink Clone() => (NavigationLink)MemberwiseClone();
  }
}