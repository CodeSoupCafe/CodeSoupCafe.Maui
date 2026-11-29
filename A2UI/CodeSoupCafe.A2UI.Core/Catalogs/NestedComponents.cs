namespace CodeSoupCafe.A2UI.Core.Catalogs;

using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Surfaces;

/// <summary>One problem a flatten found: the component it is about (none for a top-level item) and what is wrong.</summary>
public sealed record FlattenError(string? ComponentId, string Detail);

/// <summary>The flat items, each parent before its children, and the problems that kept a child out.</summary>
public sealed record FlatComponents(IReadOnlyList<JsonObject> Items, IReadOnlyList<FlattenError> Errors);

/// <summary>The nested form back to the A2UI flat list: a child written in place becomes its own item, and its parent names it by id.</summary>
public static class NestedComponents
{
  private const string MissingIdFormat = "A child of {0} has no id, so it does not show.";
  private const string DuplicateIdFormat = "The id {0} is used two times in this call, so the second one does not show. Give each component its own id.";
  private const string UnnamedParent = "a component with no id";

  /// <summary>The items in order, each parent before its children. A child given as an id stays an id.</summary>
  public static FlatComponents Flatten(IEnumerable<JsonObject> items, IReadOnlyDictionary<string, string[]> childProperties)
  {
    ArgumentNullException.ThrowIfNull(items);
    ArgumentNullException.ThrowIfNull(childProperties);
    var flat = new List<JsonObject>();
    var errors = new List<FlattenError>();
    var seen = new HashSet<string>(StringComparer.Ordinal);
    foreach (var item in items)
      Add((JsonObject)item.DeepClone(), childProperties, flat, errors, seen);
    return new FlatComponents(flat, errors);
  }

  private static bool Add(JsonObject item, IReadOnlyDictionary<string, string[]> childProperties, List<JsonObject> flat, List<FlattenError> errors, HashSet<string> seen)
  {
    var id = IdOf(item);
    if (id is not null && !seen.Add(id))
    {
      errors.Add(new FlattenError(id, string.Format(System.Globalization.CultureInfo.InvariantCulture, DuplicateIdFormat, id)));
      return false;
    }

    flat.Add(item);
    var name = item[ComponentNode.ComponentProperty] is JsonValue value && value.TryGetValue<string>(out var component) ? component : null;
    if (name is null || !childProperties.TryGetValue(name, out var properties))
      return true;

    foreach (var property in properties)
    {
      switch (item[property])
      {
        case JsonObject child when IsComponent(child):
          if (Reference(child, id, childProperties, flat, errors, seen) is { } childId)
            item[property] = childId;
          else
            item.Remove(property);
          break;
        case JsonArray children:
          item[property] = new JsonArray(children
            .Select(entry => entry is JsonObject child && IsComponent(child) ? Reference(child, id, childProperties, flat, errors, seen) : entry?.DeepClone())
            .Where(entry => entry is not null)
            .ToArray());
          break;
      }
    }

    return true;
  }

  private static string? IdOf(JsonObject item) =>
    item[ComponentNode.IdProperty] is JsonValue value && value.TryGetValue<string>(out var id) && !string.IsNullOrWhiteSpace(id) ? id : null;

  private static bool IsComponent(JsonObject node) => node[ComponentNode.ComponentProperty] is JsonValue;

  // A copy of the child goes to the list on its own, and the parent keeps its id; a child with no id or a used id is left out and reported.
  private static JsonNode? Reference(JsonObject child, string? parentId, IReadOnlyDictionary<string, string[]> childProperties, List<JsonObject> flat, List<FlattenError> errors, HashSet<string> seen)
  {
    var copy = (JsonObject)child.DeepClone();
    if (IdOf(copy) is not { } childId)
    {
      errors.Add(new FlattenError(parentId, string.Format(System.Globalization.CultureInfo.InvariantCulture, MissingIdFormat, parentId ?? UnnamedParent)));
      return null;
    }

    return Add(copy, childProperties, flat, errors, seen) ? JsonValue.Create(childId) : null;
  }
}
