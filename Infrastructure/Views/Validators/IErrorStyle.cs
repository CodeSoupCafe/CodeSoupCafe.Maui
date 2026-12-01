
namespace CodeSoupCafe.Maui.Infrastructure.Views.Validators
{
  using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

  public interface IErrorStyle
  {
    void ShowError(View view, string message);

    void RemoveError(View view);
  }
}
