namespace CodeSoupCafe.Maui.Graphics.Vector;

/// <summary>Turns a source string into a vector source.</summary>
public interface IVectorSourceResolver
{
  IVectorSource Resolve(string source);
}

/// <summary>One allowed source form. The resolver asks each form in order.</summary>
public interface IVectorSourceForm
{
  bool CanResolve(string source);

  IVectorSource Resolve(string source);
}

/// <summary>Asks the registered forms in order; the first that accepts the string wins. A web URL resolves only when the app registers WebSvgSourceForm.</summary>
public sealed class VectorSourceResolver(IEnumerable<IVectorSourceForm> forms) : IVectorSourceResolver
{
  private readonly IVectorSourceForm[] forms = forms.ToArray();

  /// <summary>Inline SVG markup, a CscIcons constant, and an SVG file in the app package. No network.</summary>
  public static VectorSourceResolver CreateDefault() => new([new InlineSvgSourceForm(), new LibraryIconSourceForm(), new AppPackageSvgSourceForm()]);

  public IVectorSource Resolve(string source)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(source);
    return forms.FirstOrDefault(form => form.CanResolve(source))?.Resolve(source)
      ?? throw new NotSupportedException($"No registered vector source form accepts this source ({source.Length} characters).");
  }
}

/// <summary>SVG markup inside the string itself.</summary>
public sealed class InlineSvgSourceForm : IVectorSourceForm
{
  private const string SvgElementStart = "<svg";
  private const string XmlDeclarationStart = "<?xml";

  /// <summary>True when the string starts with an svg element or an XML declaration.</summary>
  public static bool IsMarkup(string source)
  {
    ArgumentNullException.ThrowIfNull(source);
    var trimmed = source.AsSpan().TrimStart();
    return trimmed.StartsWith(SvgElementStart, StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith(XmlDeclarationStart, StringComparison.OrdinalIgnoreCase);
  }

  public bool CanResolve(string source) => IsMarkup(source);

  public IVectorSource Resolve(string source) => SvgVectorSource.FromMarkup(source);
}

/// <summary>An SVG icon embedded in this library, named by a CscIcons constant.</summary>
public sealed class LibraryIconSourceForm : IVectorSourceForm
{
  public bool CanResolve(string source) => CscIcons.IsLibraryIcon(source);

  public IVectorSource Resolve(string source) => SvgVectorSource.FromStream(_ => Task.FromResult(CscIcons.Open(source)));
}

/// <summary>An SVG file in the app package. The opener is a seam for tests; the default is FileSystem.OpenAppPackageFileAsync.</summary>
public sealed class AppPackageSvgSourceForm(Func<string, Task<Stream>>? openAppPackageFile = null) : IVectorSourceForm
{
  private const string SvgExtension = ".svg";
  private const string SchemeSeparator = "://";
  private readonly Func<string, Task<Stream>> openAppPackageFile = openAppPackageFile ?? FileSystem.OpenAppPackageFileAsync;

  public bool CanResolve(string source) =>
    source.EndsWith(SvgExtension, StringComparison.OrdinalIgnoreCase) && !source.Contains(SchemeSeparator, StringComparison.Ordinal) && !CscIcons.IsLibraryIcon(source);

  public IVectorSource Resolve(string source) => SvgVectorSource.FromStream(_ => openAppPackageFile(source));
}

/// <summary>An SVG at an http or https URL. Not in the default list: an app adds it when the view may use the network.</summary>
public sealed class WebSvgSourceForm(HttpClient httpClient) : IVectorSourceForm
{
  public bool CanResolve(string source) =>
    Uri.TryCreate(source, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

  public IVectorSource Resolve(string source) => SvgVectorSource.FromStream(cancellationToken => httpClient.GetStreamAsync(new Uri(source), cancellationToken));
}
