using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.A2UI.Core.Surfaces;

namespace CodeSoupCafe.A2UI.Core.Tests;

public class BindingTests
{
  [Fact]
  public async Task ScopeExample_RelativePathsResolvePerItemAndAbsolutePathsGlobally()
  {
    var (processor, surface) = await CreateSurfaceAsync(SpecExamples.ScopeDataModel, SpecExamples.ScopeComponents);
    var resolver = processor.Resolver;
    surface.TryGetComponent("employee_list", out var list);

    var items = resolver.ResolveChildren(list["children"], new ResolutionContext(surface, BindingScope.Root));

    items.Select(item => item.Scope.BasePath).Should().Equal("/employees/0", "/employees/1");
    items.Select(item => item.Key).Should().Equal("employee_card_template@/employees/0", "employee_card_template@/employees/1");
    var names = items.Select(item =>
    {
      var cardChildren = resolver.ResolveChildren(item.Node!["children"], new ResolutionContext(surface, item.Scope));
      return (resolver.ResolveString(cardChildren[0].Node!["text"], new ResolutionContext(surface, cardChildren[0].Scope)),
              resolver.ResolveString(cardChildren[1].Node!["text"], new ResolutionContext(surface, cardChildren[1].Scope)));
    });
    names.Should().Equal(("Alice", "Acme Corp"), ("Bob", "Acme Corp"));
  }

  [Fact]
  public async Task Template_ReadPathsListTheArray()
  {
    var (processor, surface) = await CreateSurfaceAsync(SpecExamples.ScopeDataModel, SpecExamples.ScopeComponents);
    surface.TryGetComponent("employee_list", out var list);
    var readPaths = new List<string>();

    processor.Resolver.ResolveChildren(list["children"], new ResolutionContext(surface, BindingScope.Root, ReadPaths: readPaths));

    readPaths.Should().Equal("/employees");
  }

  [Fact]
  public async Task FormatString_SpecExample()
  {
    var (processor, surface) = await CreateSurfaceAsync("""{"user": {"firstName": "Alice"}, "appName": "Soup"}""", $"[{SpecExamples.FormatStringWelcome}]");
    surface.TryGetComponent("user_welcome", out var welcome);
    var readPaths = new List<string>();

    var text = processor.Resolver.ResolveString(welcome["text"], new ResolutionContext(surface, BindingScope.Root, ReadPaths: readPaths));

    text.Should().Be("Hello, Alice! Welcome back to Soup.");
    readPaths.Should().Equal("/user/firstName", "/appName");
  }

  [Fact]
  public async Task FormatString_EscapeRelativePathAndNestedCall()
  {
    var registry = FunctionRegistry.CreateBasic().Register(A2UIConstants.BasicCatalogId, new UpperFunction());
    var (processor, surface) = await CreateSurfaceAsync("""{"items": [{"name": "ann"}], "greeting": "hi"}""", "[]", registry);
    var itemContext = new ResolutionContext(surface, BindingScope.Root.ForItem("/items", 0));

    var text = FormatStringFunction.Format(@"\${literal} ${name} ${upper(value:${/greeting}, suffix:'!')}", itemContext, processor.Resolver);

    text.Should().Be("${literal} ann HI!");
  }

  [Fact]
  public async Task Index_IsTheTemplateItemIndex()
  {
    var (processor, surface) = await CreateSurfaceAsync("{}", "[]");

    var index = processor.Resolver.Resolve(JsonNode.Parse("""{"@call": "@index"}"""), new ResolutionContext(surface, BindingScope.Root.ForItem("/rows", 3)));

    index!.GetValue<int>().Should().Be(3);
  }

  [Fact]
  public async Task Literal_DoubledAtIsUnescapedAndPlainPathKeysStayLiteral()
  {
    var (processor, surface) = await CreateSurfaceAsync("""{"x": 1}""", "[]");

    var value = processor.Resolver.Resolve(JsonNode.Parse("""{"@@path": "/x", "path": "/x"}"""), new ResolutionContext(surface, BindingScope.Root));

    JsonNode.DeepEquals(value, JsonNode.Parse("""{"@path": "/x", "path": "/x"}""")).Should().BeTrue();
  }

  [Fact]
  public async Task Literal_UnknownSingleAtDirectiveIsRejected()
  {
    var (processor, surface) = await CreateSurfaceAsync("{}", "[]");

    var resolve = () => processor.Resolver.Resolve(JsonNode.Parse("""{"@type": "x"}"""), new ResolutionContext(surface, BindingScope.Root));

    resolve.Should().Throw<A2UIProtocolException>().Which.Code.Should().Be(A2UIErrorCodes.ValidationFailed);
  }

  [Fact]
  public async Task Boolean_ValidationResultCoercesToValid()
  {
    var (processor, surface) = await CreateSurfaceAsync("""{"check": {"valid": false, "message": "no"}, "flag": true}""", "[]");
    var context = new ResolutionContext(surface, BindingScope.Root);

    processor.Resolver.ResolveBoolean(JsonNode.Parse("""{"@path": "/check"}"""), context).Should().BeFalse();
    processor.Resolver.ResolveBoolean(JsonNode.Parse("""{"@path": "/flag"}"""), context).Should().BeTrue();
    processor.Resolver.ResolveBoolean(JsonNode.Parse("""{"@path": "/missing"}"""), context).Should().BeFalse();
  }

  [Fact]
  public async Task UserActivationFunction_IsBlockedInAPassiveBinding()
  {
    var registry = FunctionRegistry.CreateBasic().Register(A2UIConstants.BasicCatalogId, new OpenUrlFunction());
    var (processor, surface) = await CreateSurfaceAsync("{}", "[]", registry);
    var call = JsonNode.Parse("""{"@call": "openUrl", "args": {"url": "https://example.com"}}""");

    var passive = () => processor.Resolver.Resolve(call, new ResolutionContext(surface, BindingScope.Root));

    passive.Should().Throw<A2UIProtocolException>().Which.Code.Should().Be(A2UIErrorCodes.ExpressionError);
    processor.Resolver.Resolve(call, new ResolutionContext(surface, BindingScope.Root, IsUserActivation: true))!.GetValue<bool>().Should().BeTrue();
  }

  internal static async Task<(A2UIProcessor Processor, Surface Surface)> CreateSurfaceAsync(string dataModel, string components, FunctionRegistry? registry = null)
  {
    var processor = new A2UIProcessor(registry ?? FunctionRegistry.CreateBasic());
    var reply = await processor.ProcessJsonAsync(
      $$$"""{"version": "1.0", "createSurface": {"surfaceId": "s", "dataModel": {{{dataModel}}}, "components": {{{components}}}}}""",
      CancellationToken.None);
    reply.Should().BeNull();
    processor.Surfaces.TryGet("s", out var surface);
    return (processor, surface);
  }

  private sealed class UpperFunction : IRendererFunction
  {
    public string Name => "upper";

    public FunctionCallers AllowedCallers => FunctionCallers.Renderer;

    public bool RequiresUserActivation => false;

    public JsonObject Definition => new();

    public JsonNode? Invoke(FunctionInvocation invocation) =>
      JsonValue.Create(DynamicValueResolver.ToText(invocation.Arguments["value"])!.ToUpperInvariant() + DynamicValueResolver.ToText(invocation.Arguments["suffix"]));
  }

  private sealed class OpenUrlFunction : IRendererFunction
  {
    public string Name => "openUrl";

    public FunctionCallers AllowedCallers => FunctionCallers.Renderer;

    public bool RequiresUserActivation => true;

    public JsonObject Definition => new();

    public JsonNode? Invoke(FunctionInvocation invocation) => JsonValue.Create(true);
  }
}
