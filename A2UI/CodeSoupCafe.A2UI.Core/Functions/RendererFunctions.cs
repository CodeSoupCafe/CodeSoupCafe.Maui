namespace CodeSoupCafe.A2UI.Core.Functions;

using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;

/// <summary>Who may call a function. The catalog names are rendererOnly, agentOnly, and rendererOrAgent.</summary>
[Flags]
public enum FunctionCallers
{
  None = 0,
  Renderer = 1,
  Agent = 2,
  RendererOrAgent = 3,
}

/// <summary>One call. Binding is null when the agent calls the function with callRendererFunction.</summary>
public sealed record FunctionInvocation(JsonObject Arguments, FunctionCallers Caller, ResolutionContext? Binding, DynamicValueResolver Resolver);

/// <summary>A function an @call can reach (Strategy). Apps register their own beside the basic ones.</summary>
public interface IRendererFunction
{
  string Name { get; }

  FunctionCallers AllowedCallers { get; }

  /// <summary>True means the function runs only from a user gesture, such as a button action.</summary>
  bool RequiresUserActivation { get; }

  /// <summary>The catalog function definition: description, returnType, and the args schema. The catalog schema is built from it.</summary>
  JsonObject Definition { get; }

  JsonNode? Invoke(FunctionInvocation invocation);

  /// <summary>The agent path awaits this. Override it when the function must wait, for example for the UI thread.</summary>
  ValueTask<JsonNode?> InvokeAsync(FunctionInvocation invocation, CancellationToken cancellationToken) => ValueTask.FromResult(Invoke(invocation));
}

public interface IFunctionRegistry
{
  bool TryGet(string catalogId, string name, out IRendererFunction function);

  /// <summary>Every registration, for the catalog schema and the capabilities payload.</summary>
  IReadOnlyList<(string CatalogId, IRendererFunction Function)> Registered { get; }
}

/// <summary>Functions by catalog id and name. A later registration replaces an earlier one.</summary>
public sealed class FunctionRegistry : IFunctionRegistry
{
  private readonly Dictionary<(string CatalogId, string Name), IRendererFunction> functions = [];
  private readonly object sync = new();

  /// <summary>A registry with the basic catalog functions in the basic catalog. Without an opener, openUrl fails with EXECUTION_ERROR.</summary>
  public static FunctionRegistry CreateBasic(IUrlOpener? urlOpener = null) =>
    new FunctionRegistry().AddBasicFunctions(Protocol.A2UIConstants.BasicCatalogId, urlOpener);

  /// <summary>A catalog that extends the basic catalog calls this with its own id.</summary>
  public FunctionRegistry AddBasicFunctions(string catalogId, IUrlOpener? urlOpener = null)
  {
    IRendererFunction[] basic =
    [
      new RequiredFunction(),
      new RegexFunction(),
      new LengthFunction(),
      new NumericFunction(),
      new EmailFunction(),
      new FormatStringFunction(),
      new FormatNumberFunction(),
      new FormatCurrencyFunction(),
      new FormatDateFunction(),
      new PluralizeFunction(),
      new OpenUrlFunction(urlOpener),
      new AndFunction(),
      new OrFunction(),
      new NotFunction(),
    ];

    foreach (var function in basic)
    {
      Register(catalogId, function);
    }

    return this;
  }

  public FunctionRegistry Register(string catalogId, IRendererFunction function)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(catalogId);
    ArgumentNullException.ThrowIfNull(function);
    lock (sync)
    {
      functions[(catalogId, function.Name)] = function;
    }

    return this;
  }

  public bool TryGet(string catalogId, string name, out IRendererFunction function)
  {
    lock (sync)
    {
      return functions.TryGetValue((catalogId, name), out function!);
    }
  }

  public IReadOnlyList<(string CatalogId, IRendererFunction Function)> Registered
  {
    get
    {
      lock (sync)
      {
        return functions.Select(entry => (entry.Key.CatalogId, entry.Value)).ToArray();
      }
    }
  }
}
