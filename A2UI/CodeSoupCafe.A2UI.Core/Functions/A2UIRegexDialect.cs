namespace CodeSoupCafe.A2UI.Core.Functions;

using System.Buffers;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>The v1.0 A2UI regex dialect: an ECMAScript (u mode) subset, a static safety check, and search matching. Bad patterns fail with EXPRESSION_ERROR.</summary>
public static class A2UIRegexDialect
{
  public const int MaximumPatternLength = 256;
  public const int MaximumValueLength = 4096;

  // A source pattern always translates to the same Regex, so checks on each keystroke parse it once.
  private static readonly ConcurrentDictionary<string, Regex> Compiled = new(StringComparer.Ordinal);

  /// <summary>Checks the pattern, then tests the value. A value over 4,096 code points does not match.</summary>
  public static bool IsMatch(string pattern, string value)
  {
    ArgumentNullException.ThrowIfNull(pattern);
    var regex = Compiled.GetOrAdd(pattern, Compile);
    return CodePointCount(value) <= MaximumValueLength && regex.IsMatch(value);
  }

  /// <summary>The equivalent .NET pattern. Throws EXPRESSION_ERROR when the pattern is not in the dialect or fails the safety check.</summary>
  public static string Translate(string pattern) => Analyze(pattern).Translated;

  // Without lookarounds the linear-time engine runs it, so bounded nested repeats the four rules allow cannot blow up.
  private static Regex Compile(string pattern)
  {
    var (translated, needsLookaround) = Analyze(pattern);
    var options = needsLookaround ? RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture : RegexOptions.CultureInvariant | RegexOptions.NonBacktracking;
    return new Regex(translated, options);
  }

  private static (string Translated, bool NeedsLookaround) Analyze(string pattern)
  {
    ArgumentNullException.ThrowIfNull(pattern);
    if (CodePointCount(pattern) > MaximumPatternLength)
    {
      throw FunctionArguments.Expression($"The regex pattern is longer than {MaximumPatternLength} code points.");
    }

    var tree = new Parser(pattern).ParsePattern();
    SafetyCheck.Run(tree);
    var output = new StringBuilder();
    Emitter.Emit(tree, output);
    return (output.ToString(), NeedsLookaround(tree));
  }

  // Lookahead and the emitted \b and \B (lookarounds) need the backtracking engine.
  private static bool NeedsLookaround(Alternation alternation) =>
    alternation.Branches.SelectMany(branch => branch.Terms).Any(term => term.Atom switch
    {
      LookaheadAtom => true,
      AssertionAtom { Kind: AssertionKind.WordBoundary or AssertionKind.NotWordBoundary } => true,
      GroupAtom group => NeedsLookaround(group.Body),
      _ => false,
    });

  private static int CodePointCount(string text) => text.EnumerateRunes().Count();

  private abstract record Node;

  private sealed record Alternation(IReadOnlyList<Sequence> Branches) : Node;

  private sealed record Sequence(IReadOnlyList<Term> Terms) : Node;

  private sealed record Term(Node Atom, int Minimum, int? Maximum, bool IsLazy, bool IsQuantified)
  {
    public bool IsUnbounded => IsQuantified && Maximum is null;
  }

  private sealed record CharacterSetAtom(CodePointSet Set) : Node;

  private sealed record GroupAtom(Alternation Body) : Node;

  private sealed record LookaheadAtom(Alternation Body, bool IsNegative) : Node;

  private sealed record AssertionAtom(AssertionKind Kind) : Node;

  private enum AssertionKind
  {
    Start = 0,
    End = 1,
    WordBoundary = 2,
    NotWordBoundary = 3,
  }

  /// <summary>Sorted, merged, inclusive code point ranges.</summary>
  private sealed class CodePointSet
  {
    public const int MaximumCodePoint = 0x10FFFF;

    public CodePointSet(IEnumerable<(int Low, int High)> ranges)
    {
      var merged = new List<(int Low, int High)>();
      foreach (var range in ranges.OrderBy(range => range.Low))
      {
        if (merged.Count > 0 && range.Low <= merged[^1].High + 1)
        {
          merged[^1] = (merged[^1].Low, Math.Max(merged[^1].High, range.High));
        }
        else
        {
          merged.Add(range);
        }
      }

      Ranges = merged;
    }

    public IReadOnlyList<(int Low, int High)> Ranges { get; }

    public static CodePointSet Single(int codePoint) => new([(codePoint, codePoint)]);

    public static CodePointSet Empty { get; } = new([]);

    public CodePointSet Union(CodePointSet other) => new(Ranges.Concat(other.Ranges));

    public CodePointSet Complement()
    {
      var result = new List<(int Low, int High)>();
      var next = 0;
      foreach (var (low, high) in Ranges)
      {
        if (low > next)
        {
          result.Add((next, low - 1));
        }

        next = high + 1;
      }

      if (next <= MaximumCodePoint)
      {
        result.Add((next, MaximumCodePoint));
      }

      return new CodePointSet(result);
    }

    public bool Overlaps(CodePointSet other) =>
      Ranges.Any(mine => other.Ranges.Any(theirs => mine.Low <= theirs.High && theirs.Low <= mine.High));
  }

  private static class Sets
  {
    public static readonly CodePointSet Digits = new([('0', '9')]);
    public static readonly CodePointSet WordCharacters = new([('0', '9'), ('A', 'Z'), ('_', '_'), ('a', 'z')]);

    // ECMAScript WhiteSpace and LineTerminator.
    public static readonly CodePointSet Whitespace = new([(0x09, 0x0D), (0x20, 0x20), (0xA0, 0xA0), (0x1680, 0x1680), (0x2000, 0x200A), (0x2028, 0x2029), (0x202F, 0x202F), (0x205F, 0x205F), (0x3000, 0x3000), (0xFEFF, 0xFEFF)]);
    public static readonly CodePointSet LineTerminators = new([(0x0A, 0x0A), (0x0D, 0x0D), (0x2028, 0x2029)]);
    public static readonly CodePointSet AnyButLineTerminators = LineTerminators.Complement();
  }

  private sealed class Parser(string pattern)
  {
    private const string SyntaxCharacters = "^$\\.*+?()[]{}|/";
    private int position;

    public Alternation ParsePattern()
    {
      var tree = ParseAlternation();
      if (position < pattern.Length)
      {
        throw Fail(pattern[position] == ')' ? "an unmatched ')'" : $"an unexpected '{pattern[position]}'");
      }

      return tree;
    }

    private Alternation ParseAlternation()
    {
      var branches = new List<Sequence> { ParseSequence() };
      while (Peek() == '|')
      {
        position++;
        branches.Add(ParseSequence());
      }

      return new Alternation(branches);
    }

    private Sequence ParseSequence()
    {
      var terms = new List<Term>();
      while (position < pattern.Length && Peek() is not ('|' or ')'))
      {
        terms.Add(ParseTerm());
      }

      return new Sequence(terms);
    }

    private Term ParseTerm()
    {
      var atom = ParseAtom();
      if (!TryParseQuantifier(out var minimum, out var maximum))
      {
        return new Term(atom, 1, 1, false, false);
      }

      if (atom is AssertionAtom or LookaheadAtom)
      {
        throw Fail("a quantifier on an assertion");
      }

      var isLazy = Peek() == '?';
      if (isLazy)
      {
        position++;
      }

      return new Term(atom, minimum, maximum, isLazy, true);
    }

    private bool TryParseQuantifier(out int minimum, out int? maximum)
    {
      (minimum, maximum) = (0, null);
      switch (Peek())
      {
        case '*':
          position++;
          return true;
        case '+':
          position++;
          minimum = 1;
          return true;
        case '?':
          position++;
          maximum = 1;
          return true;
        case '{':
          position++;
          minimum = ReadInteger() ?? throw Fail("a '{' that is not a quantifier");
          maximum = minimum;
          if (Peek() == ',')
          {
            position++;
            maximum = ReadInteger();
          }

          Expect('}');
          if (maximum < minimum)
          {
            throw Fail("a quantifier range out of order");
          }

          return true;
        default:
          return false;
      }
    }

    private Node ParseAtom()
    {
      var character = pattern[position];
      switch (character)
      {
        case '^':
          position++;
          return new AssertionAtom(AssertionKind.Start);
        case '$':
          position++;
          return new AssertionAtom(AssertionKind.End);
        case '.':
          position++;
          return new CharacterSetAtom(Sets.AnyButLineTerminators);
        case '(':
          return ParseGroup();
        case '[':
          return new CharacterSetAtom(ParseClass());
        case '\\':
          return ParseAtomEscape();
        case '*' or '+' or '?' or '{':
          throw Fail($"a quantifier '{character}' with nothing to repeat");
        case '}' or ']':
          throw Fail($"a lone '{character}'");
        default:
          return new CharacterSetAtom(CodePointSet.Single(ReadCodePoint()));
      }
    }

    private Node ParseGroup()
    {
      position++;
      Node atom;
      if (Peek() == '?')
      {
        position++;
        var marker = Peek();
        position++;
        var body = ParseAlternation();
        atom = marker switch
        {
          ':' => new GroupAtom(body),
          '=' => new LookaheadAtom(body, false),
          '!' => new LookaheadAtom(body, true),
          _ => throw Fail("lookbehind, a named group, or an inline flag"),
        };
      }
      else
      {
        atom = new GroupAtom(ParseAlternation());
      }

      Expect(')');
      return atom;
    }

    private Node ParseAtomEscape()
    {
      position++;
      var escape = Next();
      switch (escape)
      {
        case 'b':
          return new AssertionAtom(AssertionKind.WordBoundary);
        case 'B':
          return new AssertionAtom(AssertionKind.NotWordBoundary);
        case >= '1' and <= '9':
        case 'k':
          throw Fail("a backreference");
        default:
          position--;
          return new CharacterSetAtom(ParseEscapeSet(isInClass: false));
      }
    }

    // One escape after the backslash, as a set: a class escape, a control escape, or one code point.
    private CodePointSet ParseEscapeSet(bool isInClass)
    {
      var escape = Next();
      return escape switch
      {
        'd' => Sets.Digits,
        'D' => Sets.Digits.Complement(),
        'w' => Sets.WordCharacters,
        'W' => Sets.WordCharacters.Complement(),
        's' => Sets.Whitespace,
        'S' => Sets.Whitespace.Complement(),
        'p' or 'P' => throw Fail("a Unicode property escape"),
        'c' => throw Fail("a \\c control escape"),
        _ => CodePointSet.Single(ParseCharacterEscape(escape, isInClass)),
      };
    }

    private int ParseCharacterEscape(char escape, bool isInClass)
    {
      switch (escape)
      {
        case 't':
          return '\t';
        case 'n':
          return '\n';
        case 'v':
          return '\v';
        case 'f':
          return '\f';
        case 'r':
          return '\r';
        case 'b' when isInClass:
          return '\b';
        case '-' when isInClass:
          return '-';
        case '0':
          return Peek() is >= '0' and <= '9' ? throw Fail("a legacy octal escape") : '\0';
        case 'x':
          return ReadHex(2, 2);
        case 'u':
          return ParseUnicodeEscape();
        default:
          return SyntaxCharacters.Contains(escape) ? escape : throw Fail($"the escape '\\{escape}'");
      }
    }

    private int ParseUnicodeEscape()
    {
      if (Peek() == '{')
      {
        position++;
        var codePoint = ReadHex(1, 6);
        Expect('}');
        return codePoint <= CodePointSet.MaximumCodePoint ? codePoint : throw Fail("a code point above U+10FFFF");
      }

      var unit = ReadHex(4, 4);
      if (char.IsHighSurrogate((char)unit) && position + 1 < pattern.Length && pattern[position] == '\\' && pattern[position + 1] == 'u')
      {
        var mark = position;
        position += 2;
        var low = ReadHex(4, 4);
        if (char.IsLowSurrogate((char)low))
        {
          return char.ConvertToUtf32((char)unit, (char)low);
        }

        position = mark;
      }

      return unit;
    }

    private CodePointSet ParseClass()
    {
      position++;
      var isNegated = Peek() == '^';
      if (isNegated)
      {
        position++;
      }

      var set = CodePointSet.Empty;
      while (Peek() != ']')
      {
        if (position >= pattern.Length)
        {
          throw Fail("an unclosed '['");
        }

        var (low, lowSet) = ParseClassAtom();
        if (Peek() == '-' && position + 1 < pattern.Length && pattern[position + 1] != ']')
        {
          position++;
          var (high, highSet) = ParseClassAtom();
          if (lowSet is not null || highSet is not null)
          {
            throw Fail("a class escape in a range");
          }

          set = high >= low ? set.Union(new CodePointSet([(low, high)])) : throw Fail("a class range out of order");
        }
        else
        {
          set = set.Union(lowSet ?? CodePointSet.Single(low));
        }
      }

      position++;
      return isNegated ? set.Complement() : set;
    }

    // A class atom is one code point, or a class escape such as \d (returned as a set).
    private (int CodePoint, CodePointSet? Set) ParseClassAtom()
    {
      if (Peek() != '\\')
      {
        return (ReadCodePoint(), null);
      }

      position++;
      var escape = Peek();
      if (escape is 'd' or 'D' or 'w' or 'W' or 's' or 'S')
      {
        return (0, ParseEscapeSet(isInClass: true));
      }

      position++;
      return (ParseCharacterEscape(escape, isInClass: true), null);
    }

    private int ReadCodePoint()
    {
      if (Rune.DecodeFromUtf16(pattern.AsSpan(position), out var rune, out var length) != OperationStatus.Done)
      {
        throw Fail("a lone surrogate");
      }

      position += length;
      return rune.Value;
    }

    private int? ReadInteger()
    {
      var start = position;
      while (Peek() is >= '0' and <= '9')
      {
        position++;
      }

      if (position == start)
      {
        return null;
      }

      return int.TryParse(pattern[start..position], NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : throw Fail("a repeat count that is too large");
    }

    private int ReadHex(int minimumDigits, int maximumDigits)
    {
      var start = position;
      while (position - start < maximumDigits && Uri.IsHexDigit(Peek()))
      {
        position++;
      }

      return position - start >= minimumDigits
        ? int.Parse(pattern[start..position], NumberStyles.HexNumber, CultureInfo.InvariantCulture)
        : throw Fail("a bad hex escape");
    }

    private char Peek() => position < pattern.Length ? pattern[position] : '\0';

    private char Next() => position < pattern.Length ? pattern[position++] : throw Fail("a pattern that ends with '\\'");

    private void Expect(char expected)
    {
      if (Peek() != expected)
      {
        throw Fail($"a missing '{expected}'");
      }

      position++;
    }

    private Exception Fail(string what) =>
      FunctionArguments.Expression($"The regex pattern is not in the A2UI dialect: {what} at position {position}.");
  }

  private static class SafetyCheck
  {
    public static void Run(Alternation tree) => CheckAlternation(tree);

    private static void CheckAlternation(Alternation alternation)
    {
      foreach (var branch in alternation.Branches)
      {
        CheckSequence(branch);
      }
    }

    private static void CheckSequence(Sequence sequence)
    {
      var pending = new List<CodePointSet>();
      foreach (var term in sequence.Terms)
      {
        CheckTerm(term);
        var effective = Unwrap(term);
        if (effective.IsUnbounded)
        {
          var characters = CharactersOf(effective.Atom);
          if (pending.Any(previous => previous.Overlaps(characters)))
          {
            throw Reject("two adjacent unbounded repeats can match the same character");
          }

          // A repeat that must match at least once separates the repeats on each side of it.
          if (!CanMatchEmpty(effective))
          {
            pending.Clear();
          }

          pending.Add(characters);
        }
        else if (!IsZeroWidth(effective.Atom) && !CanMatchEmpty(effective))
        {
          pending.Clear();
        }
      }
    }

    private static void CheckTerm(Term term)
    {
      if (term.IsQuantified && (term.Maximum is null || term.Maximum > 1) && ContainsUnbounded(term.Atom))
      {
        throw Reject("a repeat contains an unbounded repeat");
      }

      if (term.IsUnbounded && AlternationOf(term.Atom) is { Branches.Count: > 1 } alternation)
      {
        var firsts = alternation.Branches.Select(FirstCharacters).ToArray();
        for (var left = 0; left < firsts.Length; left++)
        {
          for (var right = left + 1; right < firsts.Length; right++)
          {
            if (firsts[left].Overlaps(firsts[right]))
            {
              throw Reject("an unbounded repeat of branches that can start with the same character");
            }
          }
        }
      }

      switch (term.Atom)
      {
        case GroupAtom group:
          CheckAlternation(group.Body);
          break;
        case LookaheadAtom lookahead:
          CheckAlternation(lookahead.Body);
          break;
      }
    }

    // A group whose only content is one term counts as that term.
    private static Term Unwrap(Term term) =>
      !term.IsQuantified && term.Atom is GroupAtom { Body.Branches: [{ Terms: [var inner] }] } ? Unwrap(inner) : term;

    private static Alternation? AlternationOf(Node atom) =>
      atom is GroupAtom group
        ? group.Body.Branches is [{ Terms: [{ IsQuantified: false, Atom: GroupAtom inner }] }] ? AlternationOf(inner) : group.Body
        : null;

    private static bool ContainsUnbounded(Node atom) =>
      atom switch
      {
        GroupAtom group => group.Body.Branches.Any(branch => branch.Terms.Any(term => term.IsUnbounded || ContainsUnbounded(term.Atom))),
        LookaheadAtom lookahead => lookahead.Body.Branches.Any(branch => branch.Terms.Any(term => term.IsUnbounded || ContainsUnbounded(term.Atom))),
        _ => false,
      };

    private static CodePointSet FirstCharacters(Sequence sequence)
    {
      var first = CodePointSet.Empty;
      foreach (var term in sequence.Terms)
      {
        if (IsZeroWidth(term.Atom))
        {
          continue;
        }

        first = first.Union(term.Atom is GroupAtom group ? group.Body.Branches.Select(FirstCharacters).Aggregate(CodePointSet.Empty, (all, next) => all.Union(next)) : CharactersOf(term.Atom));
        if (!CanMatchEmpty(term))
        {
          break;
        }
      }

      return first;
    }

    private static CodePointSet CharactersOf(Node atom) =>
      atom switch
      {
        CharacterSetAtom set => set.Set,
        GroupAtom group => group.Body.Branches.SelectMany(branch => branch.Terms).Select(term => CharactersOf(term.Atom)).Aggregate(CodePointSet.Empty, (all, next) => all.Union(next)),
        _ => CodePointSet.Empty,
      };

    private static bool IsZeroWidth(Node atom) => atom is AssertionAtom or LookaheadAtom;

    private static bool CanMatchEmpty(Term term) =>
      term.Minimum == 0 || IsZeroWidth(term.Atom) || (term.Atom is GroupAtom group && group.Body.Branches.Any(branch => branch.Terms.All(CanMatchEmpty)));

    private static Exception Reject(string reason) => FunctionArguments.Expression($"The regex pattern fails the A2UI safety check: {reason}.");
  }

  private static class Emitter
  {
    // ECMAScript ^ and $ match only at the ends of the value.
    private const string WordClass = "[0-9A-Z_a-z]";

    public static void Emit(Alternation alternation, StringBuilder output)
    {
      for (var index = 0; index < alternation.Branches.Count; index++)
      {
        if (index > 0)
        {
          output.Append('|');
        }

        foreach (var term in alternation.Branches[index].Terms)
        {
          EmitTerm(term, output);
        }
      }
    }

    private static void EmitTerm(Term term, StringBuilder output)
    {
      output.Append("(?:");
      EmitAtom(term.Atom, output);
      output.Append(')');
      if (!term.IsQuantified)
      {
        return;
      }

      output.Append(CultureInfo.InvariantCulture, $"{{{term.Minimum},{term.Maximum?.ToString(CultureInfo.InvariantCulture)}}}");
      if (term.IsLazy)
      {
        output.Append('?');
      }
    }

    private static void EmitAtom(Node atom, StringBuilder output)
    {
      switch (atom)
      {
        case CharacterSetAtom set:
          EmitSet(set.Set, output);
          break;
        case GroupAtom group:
          Emit(group.Body, output);
          break;
        case LookaheadAtom lookahead:
          output.Append(lookahead.IsNegative ? "(?!" : "(?=");
          Emit(lookahead.Body, output);
          output.Append(')');
          break;
        case AssertionAtom { Kind: AssertionKind.Start }:
          output.Append(@"\A");
          break;
        case AssertionAtom { Kind: AssertionKind.End }:
          output.Append(@"\z");
          break;
        case AssertionAtom { Kind: AssertionKind.WordBoundary }:
          output.Append($"(?:(?<={WordClass})(?!{WordClass})|(?<!{WordClass})(?={WordClass}))");
          break;
        case AssertionAtom { Kind: AssertionKind.NotWordBoundary }:
          output.Append($"(?:(?<={WordClass})(?={WordClass})|(?<!{WordClass})(?!{WordClass}))");
          break;
      }
    }

    // A code point set as UTF-16: one class for the BMP part, and surrogate pairs for the rest.
    private static void EmitSet(CodePointSet set, StringBuilder output)
    {
      // Surrogate units are left out of the BMP class, so an astral character only matches as a whole code point.
      var alternatives = new List<string>();
      var bmp = set.Ranges.Where(range => range.Low <= 0xFFFF).Select(range => (range.Low, High: Math.Min(range.High, 0xFFFF))).ToArray();
      var units = new CodePointSet(bmp).Complement().Union(new CodePointSet([(0xD800, 0xDFFF), (0x10000, CodePointSet.MaximumCodePoint)])).Complement();
      if (units.Ranges.Count > 0)
      {
        alternatives.Add("[" + string.Concat(units.Ranges.Select(range => Unit(range.Low) + (range.High > range.Low ? "-" + Unit(range.High) : string.Empty))) + "]");
      }

      foreach (var (low, high) in set.Ranges.Where(range => range.High > 0xFFFF).Select(range => (Math.Max(range.Low, 0x10000), range.High)))
      {
        alternatives.AddRange(AstralRange(low, high));
      }

      output.Append(alternatives.Count == 0 ? "[^\\s\\S]" : string.Join('|', alternatives));
    }

    // An astral range as at most three surrogate-pair parts: a partial first block, the full blocks, a partial last block.
    private static IEnumerable<string> AstralRange(int low, int high)
    {
      const int FirstLowUnit = 0xDC00;
      const int LastLowUnit = 0xDFFF;
      var (firstHigh, firstLow) = Units(low);
      var (lastHigh, lastLow) = Units(high);
      if (firstHigh == lastHigh)
      {
        yield return $"{Unit(firstHigh)}[{Unit(firstLow)}-{Unit(lastLow)}]";
        yield break;
      }

      var fullStart = firstLow == FirstLowUnit ? firstHigh : firstHigh + 1;
      var fullEnd = lastLow == LastLowUnit ? lastHigh : lastHigh - 1;
      if (firstLow != FirstLowUnit)
      {
        yield return $"{Unit(firstHigh)}[{Unit(firstLow)}-{Unit(LastLowUnit)}]";
      }

      if (fullStart <= fullEnd)
      {
        yield return $"[{Unit(fullStart)}-{Unit(fullEnd)}][{Unit(FirstLowUnit)}-{Unit(LastLowUnit)}]";
      }

      if (lastLow != LastLowUnit)
      {
        yield return $"{Unit(lastHigh)}[{Unit(FirstLowUnit)}-{Unit(lastLow)}]";
      }
    }

    private static (int High, int Low) Units(int codePoint)
    {
      var pair = char.ConvertFromUtf32(codePoint);
      return (pair[0], pair[1]);
    }

    private static string Unit(int value) => $"\\u{value:X4}";
  }
}
