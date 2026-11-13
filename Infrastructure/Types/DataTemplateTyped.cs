namespace CodeSoupCafe.Maui.Infrastructure
{
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;

  public class DataTemplateTyped<T> : DataTemplate
  {
    public DataTemplateTyped() : base(typeof(T))
    {
    }
  }
}