
namespace CodeSoupCafe.Maui.Infrastructure.Extensions
{
  using System.Security.Cryptography;

  public static class ByteExtensions
  {
    public static byte[] CreateCryptographicallySecureBytes(this byte byteRef, int depth = 64)
    {
      using (var provider = new RNGCryptoServiceProvider())
      {
        var bytes = new byte[depth];
        provider.GetBytes(bytes);

        return bytes;
      }
    }
  }
}
