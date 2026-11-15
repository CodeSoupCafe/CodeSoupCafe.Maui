namespace CodeSoupCafe.Maui.Collections;

using System.Text;

/// <summary>Maps a fast scroll thumb fraction to a row and its bubble key. Rows are in list order; 0 is the first row, 1 the last.</summary>
public sealed class SortedKeyIndex
{
  /// <summary>The key for a title that starts with a digit, a symbol, or nothing.</summary>
  public const string OtherKey = "#";

  private readonly string[] keys;
  private readonly int[] runStarts;

  public SortedKeyIndex(IEnumerable<string> rowKeys)
  {
    keys = rowKeys.ToArray();
    runStarts = new int[keys.Length];
    for (var row = 0; row < keys.Length; row++)
    {
      runStarts[row] = row > 0 && string.Equals(keys[row], keys[row - 1], StringComparison.Ordinal) ? runStarts[row - 1] : row;
    }
  }

  public static SortedKeyIndex Empty { get; } = new([]);

  public int Count => keys.Length;

  public string KeyAt(int row) => keys.Length == 0 ? string.Empty : keys[Math.Clamp(row, 0, keys.Length - 1)];

  public int RowAt(double fraction) =>
    keys.Length == 0 ? -1 : (int)Math.Round(Math.Clamp(fraction, 0, 1) * (keys.Length - 1), MidpointRounding.AwayFromZero);

  public double FractionAt(int row) => keys.Length <= 1 ? 0 : Math.Clamp(row, 0, keys.Length - 1) / (double)(keys.Length - 1);

  /// <summary>The first row of the key run that holds this row, so a release on "B" lands on the first "B" row.</summary>
  public int FirstRowOfRun(int row) => keys.Length == 0 ? -1 : runStarts[Math.Clamp(row, 0, keys.Length - 1)];

  /// <summary>The A-Z key of a title: its first letter without the accent, in upper case. Leading symbols are skipped. A digit or no letter gives "#".</summary>
  public static string LetterOf(string? title)
  {
    if (string.IsNullOrEmpty(title)) return OtherKey;

    foreach (var character in title)
    {
      if (char.IsDigit(character)) return OtherKey;
      if (!char.IsLetter(character)) continue;

      var baseLetter = character.ToString().Normalize(NormalizationForm.FormD)[0];
      return char.ToUpperInvariant(baseLetter).ToString();
    }

    return OtherKey;
  }
}
