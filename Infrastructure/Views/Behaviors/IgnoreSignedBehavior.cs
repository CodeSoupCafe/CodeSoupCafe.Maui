namespace CodeSoupCafe.Maui.Infrastructure.Views.Behaviors
{
  public class IgnoreSignedBehavior : EntryBehaviorAdapter
  {
    public IgnoreSignedBehavior()
    {
      ValidationCheck = (e, ot) =>
      {
        if (int.TryParse(e.Text, out var value))
          e.Text = value.ToString();
      };
    }
  }
}