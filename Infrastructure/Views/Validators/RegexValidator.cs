
namespace CodeSoupCafe.Maui.Infrastructure.Views.Validators
{
  using CodeSoupCafe.Maui.Infrastructure.Resources;
  using System.Text.RegularExpressions;

  public class RegexValidator : IValidator
  {
    public string Message { get; set; } = AppStrings.InvalidFormat;

    public string Format { get; set; }

    public bool Check(string value)
    {
      if (!string.IsNullOrEmpty(value))
      {
        var format = new Regex(Format);

        return format.IsMatch(value);
      }
      else
      {
        return false;
      }
    }
  }
}