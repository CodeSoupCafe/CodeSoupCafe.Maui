using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.A2UI.Core.Surfaces;

namespace CodeSoupCafe.A2UI.Core.Tests;

public class ProcessorTests
{
  private const string CreateProfileCard = """{"version": "1.0", "createSurface": {"surfaceId": "user_profile_card"}}""";

  [Fact]
  public async Task ProfileCard_BuildsTheTree()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());

    (await processor.ProcessJsonAsync(CreateProfileCard, CancellationToken.None)).Should().BeNull();
    (await processor.ProcessJsonAsync(SpecExamples.UpdateComponentsProfileCard, CancellationToken.None)).Should().BeNull();

    processor.Surfaces.TryGet("user_profile_card", out var surface).Should().BeTrue();
    var children = processor.Resolver.ResolveChildren(surface.Root!["children"], Context(surface));
    children.Select(child => child.Node!.Component).Should().Equal("Text", "Text");
    processor.Resolver.ResolveString(children[1].Node!["text"], Context(surface)).Should().Be("Software Engineer");
  }

  [Fact]
  public async Task ComponentsBeforeRoot_AreBufferedUntilRootArrives()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    await processor.ProcessJsonAsync(CreateProfileCard, CancellationToken.None);

    await processor.ProcessJsonAsync(Update("""{"id": "title", "component": "Text", "text": "Welcome"}"""), CancellationToken.None);
    processor.Surfaces.TryGet("user_profile_card", out var surface);
    surface.Root.Should().BeNull();

    await processor.ProcessJsonAsync(Update("""{"id": "root", "component": "Column", "children": ["title"]}"""), CancellationToken.None);

    surface.Root.Should().NotBeNull();
    processor.Resolver.ResolveChildren(surface.Root!["children"], Context(surface)).Single().IsPlaceholder.Should().BeFalse();
  }

  [Fact]
  public async Task MissingChild_IsAPlaceholderUntilItArrives()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    await processor.ProcessJsonAsync(CreateProfileCard, CancellationToken.None);
    await processor.ProcessJsonAsync(Update("""{"id": "root", "component": "Column", "children": ["later"]}"""), CancellationToken.None);
    processor.Surfaces.TryGet("user_profile_card", out var surface);

    var child = processor.Resolver.ResolveChildren(surface.Root!["children"], Context(surface)).Single();

    child.IsPlaceholder.Should().BeTrue();
    child.ComponentId.Should().Be("later");
  }

  [Fact]
  public async Task CreateSurface_AppliesTheDataModelBeforeTheComponents()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    var bound = new List<string?>();
    processor.Surfaces.SurfaceCreated += (_, surface) => surface.ComponentsChanged += (_, _) =>
      bound.Add(processor.Resolver.ResolveString(surface.Root!["text"], Context(surface)));

    await processor.ProcessJsonAsync(
      """{"version": "1.0", "createSurface": {"surfaceId": "s", "dataModel": {"title": "Hi"}, "components": [{"id": "root", "component": "Text", "text": {"@path": "/title"}}]}}""",
      CancellationToken.None);

    bound.Should().Equal("Hi");
  }

  [Fact]
  public async Task CreateSurfaceTwice_IsAnIntegrityError()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    await processor.ProcessJsonAsync(CreateProfileCard, CancellationToken.None);

    var reply = await processor.ProcessJsonAsync(CreateProfileCard, CancellationToken.None);

    reply!.Error!.Code.Should().Be(A2UIErrorCodes.IntegrityError);
    reply.Error.SurfaceId.Should().Be("user_profile_card");
  }

  [Fact]
  public async Task DeletedSurface_CanBeCreatedAgain()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    await processor.ProcessJsonAsync(CreateProfileCard, CancellationToken.None);
    await processor.ProcessJsonAsync(SpecExamples.DeleteSurface, CancellationToken.None);

    (await processor.ProcessJsonAsync(CreateProfileCard, CancellationToken.None)).Should().BeNull();
  }

  [Fact]
  public async Task UpdateOnUnknownSurface_IsAnIntegrityError()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());

    var reply = await processor.ProcessJsonAsync(SpecExamples.UpdateDataModelFirstName, CancellationToken.None);

    reply!.Error!.Code.Should().Be(A2UIErrorCodes.IntegrityError);
  }

  [Fact]
  public async Task InvalidComponentId_IsRejectedAndTheRestApply()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    await processor.ProcessJsonAsync(CreateProfileCard, CancellationToken.None);

    var reply = await processor.ProcessJsonAsync(
      Update("""{"id": "user-card", "component": "Card"}""", """{"id": "user_card", "component": "Card"}""", """{"id": "1st_item", "component": "Text"}"""),
      CancellationToken.None);

    reply!.Error!.Code.Should().Be(A2UIErrorCodes.ValidationFailed);
    processor.Surfaces.TryGet("user_profile_card", out var surface);
    surface.ComponentIds.Should().Equal("user_card");
  }

  [Fact]
  public async Task UpdateDataModel_SpecExamplesApply()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    await processor.ProcessJsonAsync("""{"version": "1.0", "createSurface": {"surfaceId": "surface_123"}}""", CancellationToken.None);
    processor.Surfaces.TryGet("surface_123", out var surface);

    await processor.ProcessJsonAsync(SpecExamples.UpdateDataModelFirstName, CancellationToken.None);
    surface.DataModel.Get("/user/firstName")!.GetValue<string>().Should().Be("Alice");

    surface.DataModel.Set("/user/tempData", 5);
    await processor.ProcessJsonAsync(SpecExamples.UpdateDataModelRemove, CancellationToken.None);
    surface.DataModel.Get("/user/tempData").Should().BeNull();

    await processor.ProcessJsonAsync(SpecExamples.UpdateDataModelReplace, CancellationToken.None);
    surface.DataModel.Get("/user/lastName")!.GetValue<string>().Should().Be("Smith");
    surface.DataModel.Get("/preferences/theme")!.GetValue<string>().Should().Be("dark");
  }

  [Fact]
  public async Task CallRendererFunction_RunsAnAgentCallableFunction()
  {
    var registry = FunctionRegistry.CreateBasic().Register(A2UIConstants.BasicCatalogId, new ScreenResolutionFunction(FunctionCallers.RendererOrAgent));
    var processor = new A2UIProcessor(registry);

    var reply = await processor.ProcessJsonAsync(SpecExamples.CallRendererFunction, CancellationToken.None);

    reply!.RendererFunctionResponse!.FunctionCallId.Should().Be("get_device_resolution_123");
    JsonNode.DeepEquals(reply.RendererFunctionResponse.Value, new JsonArray(1920, 1080)).Should().BeTrue();
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public async Task CallRendererFunction_RefusesUnknownAndRendererOnlyFunctions(bool registerRendererOnly)
  {
    var registry = FunctionRegistry.CreateBasic();
    if (registerRendererOnly)
    {
      registry.Register(A2UIConstants.BasicCatalogId, new ScreenResolutionFunction(FunctionCallers.Renderer));
    }

    var reply = await new A2UIProcessor(registry).ProcessJsonAsync(SpecExamples.CallRendererFunction, CancellationToken.None);

    reply!.RendererFunctionResponse!.Error!.Code.Should().Be(A2UIErrorCodes.InvalidFunctionCall);
  }

  [Fact]
  public async Task AgentFunctionResponse_CompletesThePendingCall()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    var (request, result) = processor.CallAgentFunction("contact_form_1", "verifyProvider", "https://example.com/catalogs/healthcare.json", new JsonObject { ["providerId"] = "PRV-102" });
    var response = SpecExamples.AgentFunctionResponseSuccess.Replace("verify_provider_99", request.CallAgentFunction!.FunctionCallId, StringComparison.Ordinal);

    (await processor.ProcessJsonAsync(response, CancellationToken.None)).Should().BeNull();

    (await result)!["name"]!.GetValue<string>().Should().Be("Acme Provider");
  }

  [Fact]
  public async Task AgentFunctionResponseError_FailsThePendingCall()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    var (request, result) = processor.CallAgentFunction("contact_form_1", "verifyProvider", "https://example.com/catalogs/healthcare.json", []);
    var response = SpecExamples.AgentFunctionResponseFailure.Replace("verify_provider_99", request.CallAgentFunction!.FunctionCallId, StringComparison.Ordinal);

    await processor.ProcessJsonAsync(response, CancellationToken.None);

    var awaitResult = async () => await result;
    (await awaitResult.Should().ThrowAsync<A2UIProtocolException>()).Which.Code.Should().Be("PROVIDER_NOT_FOUND");
  }

  [Fact]
  public async Task AgentFunctionResponseForUnknownCall_IsAnError()
  {
    var reply = await new A2UIProcessor(FunctionRegistry.CreateBasic()).ProcessJsonAsync(SpecExamples.AgentFunctionResponseSuccess, CancellationToken.None);

    reply!.Error!.FunctionCallId.Should().Be("verify_provider_99");
  }

  [Fact]
  public async Task BadLine_BecomesAnErrorReply()
  {
    var reply = await new A2UIProcessor(FunctionRegistry.CreateBasic()).ProcessJsonAsync("{", CancellationToken.None);

    reply!.Error!.Code.Should().Be(A2UIErrorCodes.ValidationFailed);
  }

  private static ResolutionContext Context(Surface surface) => new(surface, BindingScope.Root);

  private static string Update(params string[] components) =>
    $$$"""{"version": "1.0", "updateComponents": {"surfaceId": "user_profile_card", "components": [{{{string.Join(",", components)}}}]}}""";

  private sealed class ScreenResolutionFunction(FunctionCallers allowedCallers) : IRendererFunction
  {
    public string Name => "getScreenResolution";

    public FunctionCallers AllowedCallers => allowedCallers;

    public bool RequiresUserActivation => false;

    public JsonObject Definition => new();

    public JsonNode? Invoke(FunctionInvocation invocation) => new JsonArray(1920, 1080);
  }
}
