using CodeSoupCafe.Maui.Infrastructure.Resources;

namespace CodeSoupCafe.Maui.Infrastructure.Views.Behaviors
{
  public class IsMatchingFieldsBehavior : EntryBehaviorAdapter
  {
    public IsMatchingFieldsBehavior()
    {
      ValidationCheck = (e, ot) =>
      {
        if (string.IsNullOrWhiteSpace(ot))
        {
          ErrorMessage = GlobalStrings.ValidationCannotBeEmpty;

          return;
        }

        ErrorMessage = StringValue == e.Text ? "" : GlobalStrings.ValidationPasswordNotMatch;
      };
    }
  }
}