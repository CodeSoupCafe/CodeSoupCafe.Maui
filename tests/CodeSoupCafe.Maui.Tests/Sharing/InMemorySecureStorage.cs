using Microsoft.Maui.Storage;

namespace CodeSoupCafe.Maui.Tests.Sharing;

/// <summary>SecureStorage stand-in, so ShareSigner runs without a device.</summary>
internal sealed class InMemorySecureStorage : ISecureStorage
{
  private readonly Dictionary<string, string> values = [];

  public Task<string?> GetAsync(string key) => Task.FromResult(values.TryGetValue(key, out var value) ? value : null);

  public Task SetAsync(string key, string value)
  {
    values[key] = value;
    return Task.CompletedTask;
  }

  public bool Remove(string key) => values.Remove(key);

  public void RemoveAll() => values.Clear();
}
