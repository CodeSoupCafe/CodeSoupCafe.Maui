using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Controls.Xaml;

namespace CodeSoupCafe.Maui.Infrastructure.Views.Cells
{
  [XamlCompilation(XamlCompilationOptions.Compile)]
  public partial class EmptyPaddingViewCell : ViewCell
  {
    public EmptyPaddingViewCell()
    {
      InitializeComponent();
    }
  }
}