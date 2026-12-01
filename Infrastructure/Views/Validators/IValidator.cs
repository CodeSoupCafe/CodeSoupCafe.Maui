namespace CodeSoupCafe.Maui.Infrastructure.Views.Validators
{
  public interface IValidator
  {
    string Message { get; set; }

    bool Check(string value);
  }
}
