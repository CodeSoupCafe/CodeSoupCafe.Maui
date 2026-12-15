namespace CodeSoupCafe.Maui.Controls;

/// <summary>A key in a text (for example <c>@agent-id</c> or <c>#42</c>) that shows as a rounded pill with its label.</summary>
public sealed record TextPill(int Start, string Key, string Label)
{
  public const string Ellipsis = "…";
  public const float HorizontalPadding = 6f;
  public const float VerticalPadding = 1f;
  public const float CornerRadius = 6f;

  public int End => Start + Key.Length;

  /// <summary>Every key in <paramref name="text"/> that stands as a whole word and is in <paramref name="labelsByKey"/>.</summary>
  public static IReadOnlyList<TextPill> FindAll(string? text, IReadOnlyDictionary<string, string>? labelsByKey)
  {
    if (string.IsNullOrEmpty(text) || labelsByKey is not { Count: > 0 })
    {
      return [];
    }

    var pills = new List<TextPill>();
    var index = 0;
    while (index < text.Length)
    {
      if (char.IsWhiteSpace(text[index]))
      {
        index++;
        continue;
      }

      var wordEnd = index;
      while (wordEnd < text.Length && !char.IsWhiteSpace(text[wordEnd]))
      {
        wordEnd++;
      }

      // Trailing punctuation ("#42," or "@translator?") is not part of the key.
      var keyEnd = wordEnd;
      while (keyEnd > index + 1 && !IsKeyCharacter(text[keyEnd - 1]))
      {
        keyEnd--;
      }

      // Leading punctuation ("(#42)" or "\"@translator\"") is not part of the key either; a key may start with a symbol, so each start up to the first letter is tried.
      for (var keyStart = index; keyStart < keyEnd; keyStart++)
      {
        var key = text[keyStart..keyEnd];
        if (labelsByKey.TryGetValue(key, out var label))
        {
          pills.Add(new TextPill(keyStart, key, label));
          break;
        }

        if (IsKeyCharacter(text[keyStart]))
        {
          break;
        }
      }

      index = wordEnd;
    }

    return pills;
  }

  /// <summary>The pill that holds the character at <paramref name="characterIndex"/>, or null.</summary>
  public static TextPill? At(IReadOnlyList<TextPill> pills, int characterIndex)
  {
    foreach (var pill in pills)
    {
      if (characterIndex >= pill.Start && characterIndex < pill.End)
      {
        return pill;
      }
    }

    return null;
  }

  private static bool IsKeyCharacter(char character) => char.IsLetterOrDigit(character) || character is '-' or '_';
}
