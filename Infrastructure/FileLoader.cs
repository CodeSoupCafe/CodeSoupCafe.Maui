namespace CodeSoupCafe.Maui.Infrastructure
{
  using System;
  using System.Collections.Generic;
  using System.IO;
  using System.Reflection;
  using System.Xml;
  using Splat;
  using Newtonsoft.Json;

  public class FileLoader
  {
    public static string LoadResource(Assembly assembly, string filename)
    {
      var absolutePath = GetFilePath(assembly, filename);
      if (assembly.GetManifestResourceStream(absolutePath) is Stream stream)
        using (var reader = new StreamReader(stream))
          return reader.ReadToEnd();

      return null;
    }

    public static Stream LoadResourceStream(Assembly assembly, string filename)
    {
      var absolutePath = GetFilePath(assembly, filename);

      if (assembly.GetManifestResourceStream(absolutePath) is Stream stream)
        return stream;

      return null;
    }

    public static IEnumerable<string> LoadResourceSvgPaths(Assembly assembly, string filename)
    {
      var xmlDocument = LoadResourceXml(assembly, filename);

      var pathNodes = xmlDocument?.GetElementsByTagName("path");

      var paths = new List<string>();

      if (pathNodes == null) return paths;

      foreach (XmlNode pathNode in pathNodes)
        paths.Add(pathNode.Attributes?.GetNamedItem("d").Value);

      return paths;
    }

    public static Dictionary<string, string> LoadResourceOutputSvgData(Assembly assembly, string filename)
    {
      var result = new Dictionary<string, string>(StringComparer.InvariantCultureIgnoreCase) { };
      var xmlDocument = LoadResourceXml(assembly, filename);

      var gNodes = xmlDocument?.GetElementsByTagName("g");

      if (gNodes == null)
      {
        return result;
      }

      try
      {
        var enumerator = gNodes.GetEnumerator();

        while (enumerator.MoveNext())
        {
          if (!(enumerator.Current is XmlNode xmlElement))
            continue;

          var pathNodes = xmlElement?.ChildNodes.Item(0);

          var identifier = xmlElement.Attributes.GetNamedItem("id")?.Value;
          var identifierValue = pathNodes.Attributes.GetNamedItem("d")?.Value;

          if (!string.IsNullOrWhiteSpace(identifierValue))
            result.Add(identifier, identifierValue);
        }
      }
      catch (Exception ex)
      {
        LogHost.Default.Error(ex, ex.Message);
      }

      return result;
    }

    public static T LoadResourceTyped<T>(Assembly assembly, string filename)
    {
      if (!(LoadResource(assembly, filename) is string data))
        return default(T);

      var objectData = JsonConvert.DeserializeObject<T>(data,
        new JsonSerializerSettings
        {
          Error = (sender, args) =>
          {
            Console.WriteLine(args.ErrorContext.Error.Message);
            args.ErrorContext.Handled = true;
          }
        });

      return objectData;
    }

    public static XmlDocument LoadResourceXml(Assembly assembly, string filename)
    {
      if (!(LoadResource(assembly, filename) is string data))
        return null;

      var doc = new XmlDocument();
      doc.LoadXml(data);

      return doc;
    }

    private static string GetFilePath(Assembly assembly, string filename)
    {
      return $"{assembly.GetName().Name}.{nameof(System.Resources)}.{filename}";
    }
  }
}