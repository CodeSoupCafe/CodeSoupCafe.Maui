namespace CodeSoupCafe.A2UI.Core.Data;

using System.Globalization;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Protocol;

/// <summary>RFC 6901 JSON Pointer over JsonNode. As A2UI says, an empty pointer and "/" both mean the whole document.</summary>
public static class JsonPointer
{
  private const string AppendToken = "-";

  /// <summary>The unescaped reference tokens. Throws when the pointer is not absolute.</summary>
  public static string[] Parse(string pointer)
  {
    ArgumentNullException.ThrowIfNull(pointer);
    if (pointer.Length == 0 || pointer == "/")
    {
      return [];
    }

    if (pointer[0] != '/')
    {
      throw new A2UIProtocolException(A2UIErrorCodes.ValidationFailed, $"The JSON Pointer '{pointer}' must start with '/'.");
    }

    return pointer[1..].Split('/').Select(token => token.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal)).ToArray();
  }

  /// <summary>The canonical form: "" for the whole document, otherwise "/a/b".</summary>
  public static string Normalize(string pointer) => Format(Parse(pointer));

  public static string Format(IEnumerable<string> tokens) =>
    string.Concat(tokens.Select(token => "/" + token.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal)));

  /// <summary>The node at the pointer, or null when any step is missing.</summary>
  public static JsonNode? Get(JsonNode? root, string pointer)
  {
    var current = root;
    foreach (var token in Parse(pointer))
    {
      current = current switch
      {
        JsonObject jsonObject => jsonObject.TryGetPropertyValue(token, out var child) ? child : null,
        JsonArray jsonArray => TryParseIndex(token, jsonArray.Count, out var index) && index < jsonArray.Count ? jsonArray[index] : null,
        _ => null,
      };

      if (current is null)
      {
        return null;
      }
    }

    return current;
  }

  /// <summary>Upsert: missing objects on the way are created. A null value removes the key. The pointer must not be the document itself.</summary>
  public static void Set(JsonNode root, string[] tokens, JsonNode? value)
  {
    if (tokens.Length == 0)
    {
      throw new ArgumentException("Set needs a pointer below the document root.", nameof(tokens));
    }

    var parent = root;
    foreach (var token in tokens[..^1])
    {
      parent = parent switch
      {
        JsonObject jsonObject => jsonObject.TryGetPropertyValue(token, out var child) && child is not null ? AsContainer(child, tokens) : CreateObject(jsonObject, token),
        JsonArray jsonArray => StepIntoArray(jsonArray, token, tokens),
        _ => throw NotAContainer(tokens),
      };
    }

    var last = tokens[^1];
    switch (parent)
    {
      case JsonObject jsonObject when value is null:
        jsonObject.Remove(last);
        break;
      case JsonObject jsonObject:
        jsonObject[last] = value;
        break;
      case JsonArray jsonArray:
        SetInArray(jsonArray, last, value, tokens);
        break;
      default:
        throw NotAContainer(tokens);
    }
  }

  private static JsonObject CreateObject(JsonObject parent, string token)
  {
    var created = new JsonObject();
    parent[token] = created;
    return created;
  }

  // A string or number on the way is an error, never overwritten.
  private static JsonNode AsContainer(JsonNode node, string[] tokens) => node is JsonObject or JsonArray ? node : throw NotAContainer(tokens);

  private static JsonNode StepIntoArray(JsonArray jsonArray, string token, string[] tokens)
  {
    if (!TryParseIndex(token, jsonArray.Count, out var index) || index > jsonArray.Count)
    {
      throw new A2UIProtocolException(A2UIErrorCodes.ValidationFailed, $"'{token}' is not an index of an array with {jsonArray.Count} items.");
    }

    if (index == jsonArray.Count)
    {
      var created = new JsonObject();
      jsonArray.Add(created);
      return created;
    }

    return jsonArray[index] is { } existing ? AsContainer(existing, tokens) : (jsonArray[index] = new JsonObject())!;
  }

  private static void SetInArray(JsonArray jsonArray, string token, JsonNode? value, string[] tokens)
  {
    if (!TryParseIndex(token, jsonArray.Count, out var index) || index > jsonArray.Count)
    {
      throw new A2UIProtocolException(A2UIErrorCodes.ValidationFailed, $"'{Format(tokens)}' is past the end of the array.");
    }

    if (value is null)
    {
      if (index < jsonArray.Count)
      {
        jsonArray.RemoveAt(index);
      }

      return;
    }

    if (index == jsonArray.Count)
    {
      jsonArray.Add(value);
    }
    else
    {
      jsonArray[index] = value;
    }
  }

  private static bool TryParseIndex(string token, int count, out int index)
  {
    if (token == AppendToken)
    {
      index = count;
      return true;
    }

    // RFC 6901: no leading zeros, no sign.
    var valid = token.Length > 0 && (token == "0" || token[0] != '0') && token.All(char.IsAsciiDigit);
    index = valid && int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) ? parsed : -1;
    return index >= 0;
  }

  private static A2UIProtocolException NotAContainer(string[] tokens) =>
    new(A2UIErrorCodes.ValidationFailed, $"'{Format(tokens)}' goes through a value that is not an object or an array.");
}
