namespace CodeSoupCafe.A2UI.Core.Binding;

using CodeSoupCafe.A2UI.Core.Data;
using CodeSoupCafe.A2UI.Core.Surfaces;

/// <summary>Where relative paths resolve. The root scope has an empty base path; a template item scope is the item path and its index.</summary>
public sealed record BindingScope(string BasePath, int? Index)
{
  public static BindingScope Root { get; } = new(string.Empty, null);

  /// <summary>An absolute path stays as it is; a relative path joins the base path.</summary>
  public string Resolve(string path)
  {
    ArgumentNullException.ThrowIfNull(path);
    return path.StartsWith('/') ? JsonPointer.Normalize(path) : JsonPointer.Normalize(BasePath + "/" + path);
  }

  public BindingScope ForItem(string arrayPath, int index) => new($"{arrayPath}/{index}", index);
}

/// <summary>What one resolution sees. ReadPaths, when set, collects every data path read, so a host can subscribe to exactly those.</summary>
public sealed record ResolutionContext(Surface Surface, BindingScope Scope, bool IsUserActivation = false, ICollection<string>? ReadPaths = null)
{
  public ResolutionContext WithScope(BindingScope scope) => this with { Scope = scope };
}
