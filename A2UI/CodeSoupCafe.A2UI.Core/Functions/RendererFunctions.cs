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

  /// <summary>True when the registration marks the function as viewing: it only shows something, so it runs on a read-only surface.</summary>
  bool IsViewing(string catalogId, string name);

  /// <summary>Every registration, for the catalog schema and the capabilities payload.</summary>
  IReadOnlyList<(string CatalogId, IRendererFunction Function)> Registered { get; }
}

/// <summary>Functions by catalog id and name. A later registration replaces an earlier one.</summary>
public sealed class FunctionRegistry : IFunctionRegistry
{
  private readonly Dictionary<(string CatalogId, string Name), (IRendererFunction Function, bool IsViewing)> functions = [];
  private readonly object sync = new();

  /// <summary>A registry with the basic catalog functions in the basic catalog. Without an opener, openUrl fails with EXECUTION_ERROR.</summary>
  public static FunctionRegistry CreateBasic(IUrlOpener? urlOpener = null) =>
    new FunctionRegistry().AddBasicFunctions(Protocol.A2UIConstants.BasicCatalogId, urlOpener);

  /// <summary>A catalog that extends the basic catalog calls this with its own id. openUrl is the one viewing function.</summary>
  public FunctionRegistry AddBasicFunctions(string catalogId, IUrlOpener? urlOpener = null)
  {
    var openUrl = new OpenUrlFunction(urlOpener);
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
      openUrl,
      new AndFunction(),
      new OrFunction(),
      new NotFunction(),
    ];

    foreach (var function in basic)
    {
      Register(catalogId, function, isViewing: ReferenceEquals(function, openUrl));
    }

    return this;
  }

  /// <summary>A viewing function only shows something, such as a page or a zoom, so it still runs from a read-only surface.</summary>
  public FunctionRegistry Register(string catalogId, IRendererFunction function, bool isViewing = false)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(catalogId);
    ArgumentNullException.ThrowIfNull(function);
    lock (sync)
    {
      functions[(catalogId, function.Name)] = (function, isViewing);
    }

    return this;
  }

  public bool TryGet(string catalogId, string name, out IRendererFunction function)
  {
    lock (sync)
    {
      var found = functions.TryGetValue((catalogId, name), out var registration);
      function = registration.Function;
      return found;
    }
  }

  public bool IsViewing(string catalogId, string name)
  {
    lock (sync)
    {
      return functions.TryGetValue((catalogId, name), out var registration) && registration.IsViewing;
    }
  }

  public IReadOnlyList<(string CatalogId, IRendererFunction Function)> Registered
  {
    get
    {
      lock (sync)
      {
        return functions.Select(entry => (entry.Key.CatalogId, entry.Value.Function)).ToArray();
      }
    }
  }
}
