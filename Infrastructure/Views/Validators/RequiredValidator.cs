using CodeSoupCafe.Maui.Infrastructure.Resources;

namespace CodeSoupCafe.Maui.Infrastructure.Views.Validators
{
  public class RequiredValidator : IValidator
  {
    public string Message { get; set; } = AppStrings.RequiredField;

    public bool Check(string value)
    {
      return !string.IsNullOrWhiteSpace(value);
    }
  }
}
