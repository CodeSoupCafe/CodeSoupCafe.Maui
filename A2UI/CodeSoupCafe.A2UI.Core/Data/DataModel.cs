namespace CodeSoupCafe.A2UI.Core.Data;

using System.Text.Json.Nodes;

/// <summary>The JSON document of one surface. A change notifies only the subscribers of that path, its parents, and its children.</summary>
public sealed class DataModel
{
  private readonly object sync = new();
  private readonly List<Subscription> subscriptions = [];
  private JsonObject root = [];

  /// <summary>A deep copy of the node at the pointer, or null when it is missing.</summary>
  public JsonNode? Get(string pointer)
  {
    lock (sync)
    {
      return JsonPointer.Get(root, pointer)?.DeepClone();
    }
  }

  /// <summary>A deep copy of the whole document.</summary>
  public JsonObject Snapshot()
  {
    lock (sync)
    {
      return (JsonObject)root.DeepClone();
    }
  }

  /// <summary>Upsert at the pointer. A null value removes the key. The empty pointer or "/" replaces the whole document.</summary>
  public void Set(string pointer, JsonNode? value)
  {
    var tokens = JsonPointer.Parse(pointer);
    var changedPath = JsonPointer.Format(tokens);
    Subscription[] notified;
    lock (sync)
    {
      var copy = value?.DeepClone();
      if (tokens.Length == 0)
      {
        root = copy as JsonObject ?? (copy is null ? [] : throw new ArgumentException("The whole data model must be a JSON object.", nameof(value)));
      }
      else
      {
        JsonPointer.Set(root, tokens, copy);
      }

      notified = subscriptions.Where(subscription => IsRelated(subscription.Path, changedPath)).ToArray();
    }

    foreach (var subscription in notified)
    {
      subscription.OnChanged(changedPath);
    }
  }

  /// <summary>Calls back with the changed pointer whenever this path, a parent, or a child changes. Dispose to stop.</summary>
  public IDisposable Subscribe(string pointer, Action<string> onChanged)
  {
    ArgumentNullException.ThrowIfNull(onChanged);
    var subscription = new Subscription(this, JsonPointer.Normalize(pointer), onChanged);
    lock (sync)
    {
      subscriptions.Add(subscription);
    }

    return subscription;
  }

  /// <summary>True when one path is the other, or a parent or child of it.</summary>
  internal static bool IsRelated(string subscribedPath, string changedPath) =>
    subscribedPath == changedPath || IsAncestor(subscribedPath, changedPath) || IsAncestor(changedPath, subscribedPath);

  private static bool IsAncestor(string ancestor, string descendant) =>
    ancestor.Length == 0 || descendant.StartsWith(ancestor + "/", StringComparison.Ordinal);

  private void Remove(Subscription subscription)
  {
    lock (sync)
    {
      subscriptions.Remove(subscription);
    }
  }

  private sealed class Subscription(DataModel owner, string path, Action<string> onChanged) : IDisposable
  {
    public string Path { get; } = path;

    public Action<string> OnChanged { get; } = onChanged;

    public void Dispose() => owner.Remove(this);
  }
}
