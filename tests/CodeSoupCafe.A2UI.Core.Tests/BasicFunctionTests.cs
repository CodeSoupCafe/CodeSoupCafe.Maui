using System.Globalization;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Catalogs;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;

namespace CodeSoupCafe.A2UI.Core.Tests;

public class BasicFunctionTests
{
  [Fact]
  public void Registry_HasEveryBasicCatalogFunctionWithItsDefinition()
  {
    var registry = FunctionRegistry.CreateBasic();

    var names = registry.Registered.Select(entry => entry.Function.Name).ToArray();

    names.Should().BeEquivalentTo(BasicCatalogDocument.FunctionNames);
    registry.Registered.Should().OnlyContain(entry => entry.Function.Definition["returnType"] != null);
    registry.Registered.Single(entry => entry.Function.Name == "openUrl").Function.RequiresUserActivation.Should().BeTrue();
  }

  [Theory]
  [InlineData("""{"@call": "required", "args": {"value": "x"}}""", true)]
  [InlineData("""{"@call": "required", "args": {"value": ""}}""", false)]
  [InlineData("""{"@call": "required", "args": {"value": []}}""", false)]
  [InlineData("""{"@call": "required", "args": {"value": {"@path": "/missing"}}}""", false)]
  [InlineData("""{"@call": "required", "args": {"value": 0}}""", true)]
  [InlineData("""{"@call": "length", "args": {"value": "abc", "min": 2, "max": 3}}""", true)]
  [InlineData("""{"@call": "length", "args": {"value": "abcd", "max": 3}}""", false)]
  [InlineData("""{"@call": "numeric", "args": {"value": "42", "min": 1, "max": 100}}""", true)]
  [InlineData("""{"@call": "numeric", "args": {"value": 101, "max": 100}}""", false)]
  [InlineData("""{"@call": "numeric", "args": {"value": "forty", "min": 1}}""", false)]
  [InlineData("""{"@call": "email", "args": {"value": "john.doe@example.com"}}""", true)]
  [InlineData("""{"@call": "email", "args": {"value": "john doe@example.com"}}""", false)]
  [InlineData("""{"@call": "regex", "args": {"value": "1234567890", "pattern": "^\\d{10}$"}}""", true)]
  [InlineData("""{"@call": "regex", "args": {"value": "12345", "pattern": "^\\d{10}$"}}""", false)]
  public async Task ValidationFunction_ReturnsAValidationResult(string call, bool isValid)
  {
    var result = await CallAsync(call);

    result!["valid"]!.GetValue<bool>().Should().Be(isValid);
  }

  [Theory]
  [InlineData("^[a-z]+@[a-z]+\\.com$", "ann@site.com", true)]
  [InlineData("^(?=.*\\d).{8,}$", "password1", true)]
  [InlineData("\\w+\\s+\\w+", "two words", true)]
  [InlineData("b", "abc", true)]
  [InlineData("^\\d$", "٣", false)]
  [InlineData("^a.b$", "a\nb", false)]
  [InlineData("^abc$", "abc\n", false)]
  [InlineData("^.$", "\U0001F600", true)]
  [InlineData("^[\\u{1F600}-\\u{1F64F}]$", "\U0001F601", true)]
  [InlineData("^\\bword\\b", "word up", true)]
  [InlineData("^[^a]$", "b", true)]
  public void RegexDialect_MatchesLikeEcmaScriptUnicodeMode(string pattern, string value, bool isMatch)
  {
    A2UIRegexDialect.IsMatch(pattern, value).Should().Be(isMatch);
  }

  [Theory]
  [InlineData("(a+)+$")]
  [InlineData("(a|ab)*c")]
  [InlineData("\\d+\\s*\\d+")]
  [InlineData("(\\w)\\1")]
  [InlineData("(?<=a)b")]
  [InlineData("(?<name>a)")]
  [InlineData("\\p{L}")]
  [InlineData("(?i)a")]
  [InlineData("\\cJ")]
  [InlineData("\\01")]
  [InlineData("a{")]
  [InlineData("]")]
  [InlineData("(?:a*b){2,}")]
  [InlineData("a{99999999999}")]
  public void RegexDialect_RejectsUnsafeOrForeignPatterns(string pattern)
  {
    var translate = () => A2UIRegexDialect.Translate(pattern);

    translate.Should().Throw<A2UIProtocolException>().Which.Code.Should().Be(A2UIErrorCodes.ExpressionError);
  }

  [Fact]
  public void RegexDialect_LoneSurrogate_IsAnExpressionError()
  {
    var loneSurrogate = new string((char)0xD800, 1);

    var translate = () => A2UIRegexDialect.Translate(loneSurrogate);

    translate.Should().Throw<A2UIProtocolException>().Which.Code.Should().Be(A2UIErrorCodes.ExpressionError);
  }

  [Fact]
  public void RegexDialect_LongPatternFailsAndLongValueDoesNotMatch()
  {
    var longPattern = () => A2UIRegexDialect.Translate(new string('a', A2UIRegexDialect.MaximumPatternLength + 1));

    longPattern.Should().Throw<A2UIProtocolException>();
    A2UIRegexDialect.IsMatch("a", new string('a', A2UIRegexDialect.MaximumValueLength + 1)).Should().BeFalse();
  }

  [Fact]
  public void RegexDialect_BoundedNestedRepeats_RunInLinearTime()
  {
    var almost = new string('a', 29);

    A2UIRegexDialect.IsMatch("^(a?){30}a{30}$", almost).Should().BeFalse();
    A2UIRegexDialect.IsMatch("^(a?){30}a{30}$", almost + "a").Should().BeTrue();
  }

  [Fact]
  public void RegexDialect_AnyCharacterTranslatesToAFewSurrogateParts()
  {
    A2UIRegexDialect.Translate("^\\S+@\\S+\\.\\S+$").Length.Should().BeLessThan(1000);
  }

  [Fact]
  public async Task FormatDate_ContactFormPattern_UsesTheTimeZone()
  {
    using var culture = new CultureScope("en-US");
    var registry = FunctionRegistry.CreateBasic().Register(A2UIConstants.BasicCatalogId, new FormatDateFunction(TimeZoneInfo.Utc));

    var text = await CallAsync("""{"@call": "formatDate", "args": {"value": "2026-02-02T15:17:00Z", "format": "E MMM d, YYYY h:mm a"}}""", registry: registry);

    text!.GetValue<string>().Should().Be("Mon Feb 2, 2026 3:17 PM");
  }

  [Theory]
  [InlineData("2026-01-16", "MMM dd, yyyy", "Jan 16, 2026")]
  [InlineData("2026-01-16T14:30:00", "HH:mm", "14:30")]
  [InlineData("2026-01-16T14:30:00", "h:mm a", "2:30 PM")]
  [InlineData("2026-01-16", "EEEE, d MMMM", "Friday, 16 January")]
  [InlineData("2026-01-16", "'Day' D 'of' yy, h 'o''clock'", "Day 16 of 26, 12 o'clock")]
  public async Task FormatDate_WallClockValue_ShowsAsWritten(string value, string format, string expected)
  {
    using var culture = new CultureScope("en-US");

    var text = await CallAsync($$$"""{"@call": "formatDate", "args": {"value": "{{{value}}}", "format": "{{{format}}}"}}""");

    text!.GetValue<string>().Should().Be(expected);
  }

  [Fact]
  public async Task FormatDate_UnknownPatternLetter_IsAnExpressionError()
  {
    var call = () => CallAsync("""{"@call": "formatDate", "args": {"value": "2026-01-16", "format": "QQQ"}}""");

    (await call.Should().ThrowAsync<A2UIProtocolException>()).Which.Code.Should().Be(A2UIErrorCodes.ExpressionError);
  }

  [Fact]
  public async Task FunctionFault_IsAnExpressionError()
  {
    var call = () => CallAsync("""{"@call": "formatDate", "args": {"value": 1e20, "format": "yyyy"}}""");

    (await call.Should().ThrowAsync<A2UIProtocolException>()).Which.Code.Should().Be(A2UIErrorCodes.ExpressionError);
  }

  [Theory]
  [InlineData("""{"@call": "formatNumber", "args": {"value": 1234.5678}}""", "1,234.568")]
  [InlineData("""{"@call": "formatNumber", "args": {"value": 1234.5, "decimals": 2}}""", "1,234.50")]
  [InlineData("""{"@call": "formatNumber", "args": {"value": 1234.5, "decimals": 0, "grouping": false}}""", "1235")]
  [InlineData("""{"@call": "formatNumber", "args": {"value": 1.005, "decimals": 2}}""", "1.01")]
  [InlineData("""{"@call": "formatCurrency", "args": {"value": 1234.5, "currency": "USD"}}""", "$1,234.50")]
  [InlineData("""{"@call": "formatCurrency", "args": {"value": 1234.5, "currency": "JPY"}}""", "1,235")]
  [InlineData("""{"@call": "formatCurrency", "args": {"value": 1234.5, "currency": "EUR", "grouping": false}}""", "1234.50")]
  public async Task FormatNumberAndCurrency_UseTheCurrentCulture(string call, string expected)
  {
    using var culture = new CultureScope("en-US");

    var text = await CallAsync(call);

    text!.GetValue<string>().Should().EndWith(expected);
  }

  [Theory]
  [InlineData("en-US", 1, "one item")]
  [InlineData("en-US", 2, "many items")]
  [InlineData("en-US", 0, "many items")]
  [InlineData("pl-PL", 3, "few")]
  [InlineData("pl-PL", 5, "many")]
  [InlineData("pl-PL", 1.5, "many items")]
  public async Task Pluralize_PicksTheCldrCategory(string cultureName, double count, string expected)
  {
    using var culture = new CultureScope(cultureName);
    var call = $$$"""{"@call": "pluralize", "args": {"value": {{{count.ToString(CultureInfo.InvariantCulture)}}}, "zero": "none", "one": "one item", "few": "few", "many": "many", "other": "many items"}}""";

    var text = await CallAsync(call);

    text!.GetValue<string>().Should().Be(expected);
  }

  [Theory]
  [InlineData("""{"@call": "and", "args": {"values": [true, {"@call": "required", "args": {"value": "x"}}]}}""", true)]
  [InlineData("""{"@call": "and", "args": {"values": [true, "false"]}}""", false)]
  [InlineData("""{"@call": "or", "args": {"values": [0, "TRUE"]}}""", true)]
  [InlineData("""{"@call": "or", "args": {"values": ["hello", null]}}""", false)]
  [InlineData("""{"@call": "not", "args": {"value": {"@call": "email", "args": {"value": "bad"}}}}""", true)]
  public async Task LogicFunctions_CoerceTheirArguments(string call, bool expected)
  {
    var result = await CallAsync(call);

    result!.GetValue<bool>().Should().Be(expected);
  }

  [Theory]
  [InlineData("true", true)]
  [InlineData("\"False\"", false)]
  [InlineData("\"hello\"", false)]
  [InlineData("0", false)]
  [InlineData("-2.5", true)]
  [InlineData("{}", false)]
  [InlineData("[]", false)]
  [InlineData("null", false)]
  public void ToBoolean_FollowsTheSpecTable(string json, bool expected)
  {
    DynamicValueResolver.ToBoolean(JsonNode.Parse(json)).Should().Be(expected);
  }

  [Fact]
  public async Task OpenUrl_OpensHttpOnlyAndOnlyFromAGesture()
  {
    var opener = new RecordingUrlOpener();
    var registry = FunctionRegistry.CreateBasic(opener);
    var (processor, surface) = await BindingTests.CreateSurfaceAsync("{}", "[]", registry);
    var gesture = new ResolutionContext(surface, BindingScope.Root, IsUserActivation: true);

    processor.Resolver.Resolve(JsonNode.Parse("""{"@call": "openUrl", "args": {"url": "https://example.com/a"}}"""), gesture);
    var script = () => processor.Resolver.Resolve(JsonNode.Parse("""{"@call": "openUrl", "args": {"url": "javascript:alert(1)"}}"""), gesture);
    var passive = () => processor.Resolver.Resolve(JsonNode.Parse("""{"@call": "openUrl", "args": {"url": "https://example.com/b"}}"""), new ResolutionContext(surface, BindingScope.Root));

    script.Should().Throw<A2UIProtocolException>().Which.Code.Should().Be(A2UIErrorCodes.ExpressionError);
    passive.Should().Throw<A2UIProtocolException>().Which.Code.Should().Be(A2UIErrorCodes.ExpressionError);
    opener.Opened.Should().Equal(new Uri("https://example.com/a"));
  }

  [Fact]
  public async Task Index_AddsTheOffset()
  {
    var (processor, surface) = await BindingTests.CreateSurfaceAsync("""{"items": ["a", "b"]}""", "[]");
    var scope = BindingScope.Root.ForItem("/items", 1);

    var index = processor.Resolver.Resolve(JsonNode.Parse("""{"@call": "@index", "args": {"offset": 1}}"""), new ResolutionContext(surface, scope));

    DynamicValueResolver.ToText(index).Should().Be("2");
  }

  [Fact]
  public async Task FormatString_AcceptsDoubleQuotedAndNullLiterals()
  {
    using var culture = new CultureScope("en-US");

    var text = await CallAsync("""{"@call": "formatString", "args": {"value": "${formatNumber(value:${/n}, decimals:1)} ${pluralize(value:1, one:\"thing\", other:'things')}"}}""", """{"n": 3}""");

    text!.GetValue<string>().Should().Be("3.0 thing");
  }

  private static async Task<JsonNode?> CallAsync(string call, string dataModel = "{}", FunctionRegistry? registry = null)
  {
    var (processor, surface) = await BindingTests.CreateSurfaceAsync(dataModel, "[]", registry);
    return processor.Resolver.Resolve(JsonNode.Parse(call), new ResolutionContext(surface, BindingScope.Root));
  }

  private sealed class RecordingUrlOpener : IUrlOpener
  {
    public List<Uri> Opened { get; } = [];

    public void Open(Uri url) => Opened.Add(url);
  }

  private sealed class CultureScope : IDisposable
  {
    private readonly CultureInfo previous = CultureInfo.CurrentCulture;

    public CultureScope(string name) => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);

    public void Dispose() => CultureInfo.CurrentCulture = previous;
  }
}
