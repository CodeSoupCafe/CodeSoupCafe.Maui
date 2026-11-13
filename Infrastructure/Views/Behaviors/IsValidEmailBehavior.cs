using CodeSoupCafe.Maui.Infrastructure.Resources;
using System;
using System.Linq;
using System.Net.Mail;

namespace CodeSoupCafe.Maui.Infrastructure.Views.Behaviors
{
  public class IsValidEmailBehavior : EntryBehaviorAdapter
  {
    public IsValidEmailBehavior()
    {
      ValidationCheck = (e, ot) =>
      {
        if (string.IsNullOrWhiteSpace(ot))
        {
          ErrorMessage = GlobalStrings.ValidationErrorEmail;

          return;
        }

        try
        {
          var emailAddress = new MailAddress(ot);

          // And if you want to be more strict:
          var hostParts = emailAddress.Host.Split('.');

          if (hostParts.Length == 1)
            throw new ArgumentException("No dot seperator"); // No dot.
          if (hostParts.Any(p => p == string.Empty))
            throw new ArgumentException("Contains double dot"); // Double dot.
          if (hostParts[^1].Length < 2)
            throw new ArgumentException("Contains double dot"); // TLD only one letter.
          if (emailAddress.User.Split('.').Any(p => p == string.Empty))
            throw new ArgumentException("Contains dot at end"); // Double dot or dot at end of user part.

          ErrorMessage = "";
        }
        catch
        {
          ErrorMessage = GlobalStrings.ValidationErrorEmail;
        }
      };
    }
  }
}