namespace CodeSoupCafe.Maui.Infrastructure
{
  using global::Microsoft.Maui.ApplicationModel;
using global::Microsoft.Maui.ApplicationModel.DataTransfer;
using global::Microsoft.Maui.Authentication;
using global::Microsoft.Maui.Devices;
using global::Microsoft.Maui.Media;
using global::Microsoft.Maui.Networking;
using global::Microsoft.Maui.Storage;
  using Microsoft.Extensions.Caching.Memory;
  using Newtonsoft.Json;
  using System;
  using System.Threading.Tasks;

  public enum CacheType
  {
    AuthenticationStatus = 1,
    BillingPurchases = 2,
    PurchaseItems = 3,
    SharedChart = 4
  }

  public static class GlobalCache
  {
    // TODO: Refine cache settings
    private static IMemoryCache CurrentCache = new MemoryCache(new MemoryCacheOptions());

    public static void Remove(string key)
    {
      CurrentCache.Remove(key);
    }

    public static T Set<T>(string key, T value, TimeSpan absoluteExpiry) => CurrentCache.Set(key, value, absoluteExpiry);

    public static bool RemoveSecure(string key)
    {
      return SecureStorage.Remove(key);
    }

    public static async Task SetSecure<T>(string key, T value)
    {
      var storageValue = JsonConvert.SerializeObject(value);

      await SecureStorage.SetAsync(key, storageValue);
    }

    public static T Get<T>(string key) => CurrentCache.TryGetValue(key, out T value) ? value : default(T);

    public static async Task<T> GetSecure<T>(string key)
    {
      var storageValue = await SecureStorage.GetAsync(key);

      return storageValue == null ? default(T) : JsonConvert.DeserializeObject<T>(storageValue);
    }
  }
}