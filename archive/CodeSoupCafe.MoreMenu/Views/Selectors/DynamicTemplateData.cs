namespace CodeSoupCafe.MoreMenu.Views.Selectors
{
  using CodeSoupCafe.MoreMenu.Views.Navigation.Models;
  using System;

  public class DynamicTemplateData : IEquatable<DynamicTemplateData>
  {
    public string Key { get; set; }
    public object Value { get; set; }

    public DynamicTemplateData(string key, object value)
    {
      Key = key;
      Value = value;
    }

    public override bool Equals(object obj) =>
        (obj is DynamicTemplateData state) && Equals(state);

    public bool Equals(DynamicTemplateData other) =>
      other != null
      && Key == other.Key
      && (Value as NavigationLink)?.Title == (other.Value as NavigationLink)?.Title;

    public override int GetHashCode() =>
      Key.GetHashCode()
      & ((Value as NavigationLink)?.GetHashCode() ?? 0);
  }
}