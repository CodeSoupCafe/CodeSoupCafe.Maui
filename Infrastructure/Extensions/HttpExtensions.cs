
namespace CodeSoupCafe.Maui.Infrastructure.Extensions
{
  using System.Net.Http;

  public static class HttpExtensions
  {
    public static HttpResponseMessage EnsureSuccessStatusCodeWithStatus(this HttpResponseMessage httpResponseMessage)
    {
      try
      {
        return httpResponseMessage.EnsureSuccessStatusCode();
      }
      catch (HttpRequestException exception)
      {
        exception.Data["StatusCode"] = httpResponseMessage.StatusCode;
        throw;
      }
    }
  }
}
