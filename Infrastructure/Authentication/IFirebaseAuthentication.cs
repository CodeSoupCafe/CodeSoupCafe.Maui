namespace CodeSoupCafe.Maui.Infrastructure.Authentication
{
  using System.Threading.Tasks;

  public interface IFirebaseAuthentication
  {
    Task<object> LoginWithEmailAndPassword(
      string email,
      string password);
    Task<object> SignUpWithEmailAndPassword(
      string email, 
      string password);
    bool SignOut();
    // Deletes the signed-in user; needs a recent sign in and throws on failure.
    Task DeleteAccount();
    bool IsSignIn { get; }
    string UserUid { get; }
  }
}
