namespace CodeSoupCafe.Maui.AgentUI.Catalog.Library;

using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.Controls;
using SkiaSharp;

/// <summary>A zoom on the VectorCanvas views of one component. callRendererFunction names no surface, so the arguments do. Returns true when a view zoomed.</summary>
public abstract class VectorCanvasFunction(VectorCanvasViewRegistry canvases) : IRendererFunction
{
  public abstract string Name { get; }

  public FunctionCallers AllowedCallers => FunctionCallers.RendererOrAgent;

  public bool RequiresUserActivation => false;

  public JsonObject Definition => BuildDefinition();

  protected abstract string Description { get; }

  /// <summary>Arguments beyond surfaceId and componentId, with their schemas.</summary>
  protected virtual IReadOnlyList<(string Name, JsonObject Schema)> ExtraArguments => [];

  /// <summary>The renderer path. A view needs the main thread, so this fails loudly when called from another thread.</summary>
  public JsonNode? Invoke(FunctionInvocation invocation)
  {
    ArgumentNullException.ThrowIfNull(invocation);
    var zoomed = false;
    foreach (var view in Targets(invocation))
    {
      if (view.MainDispatcher is { IsDispatchRequired: true })
      {
        throw new InvalidOperationException($"'{Name}' must run on the main thread when a component calls it.");
      }

      zoomed |= Apply(view, invocation.Arguments);
    }

    return JsonValue.Create(zoomed);
  }

  /// <summary>The agent path. Each view zooms on its own main thread.</summary>
  public async ValueTask<JsonNode?> InvokeAsync(FunctionInvocation invocation, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(invocation);
    var zoomed = false;
    foreach (var view in Targets(invocation))
    {
      zoomed |= view.MainDispatcher is { IsDispatchRequired: true } dispatcher
        ? await dispatcher.DispatchAsync(() => Apply(view, invocation.Arguments))
        : Apply(view, invocation.Arguments);
    }

    return JsonValue.Create(zoomed);
  }

  protected abstract bool Apply(VectorCanvasView view, JsonObject arguments);

  protected static string RequiredText(JsonObject arguments, string name) =>
    arguments[name] is JsonValue value && value.TryGetValue<string>(out var text) && !string.IsNullOrEmpty(text)
      ? text
      : throw new A2UIProtocolException(A2UIErrorCodes.InvalidFunctionCall, $"The argument '{name}' must be a non-empty string.");

  protected static float RequiredNumber(JsonObject arguments, string name) =>
    arguments[name] is JsonValue value && value.TryGetValue<double>(out var number) && double.IsFinite(number)
      ? (float)number
      : throw new A2UIProtocolException(A2UIErrorCodes.InvalidFunctionCall, $"The argument '{name}' must be a finite number.");

  protected static JsonObject NumberArgument(string description) => new() { ["type"] = "number", ["description"] = description };

  // A component on the surface may leave out surfaceId; the agent must send it.
  private IReadOnlyList<VectorCanvasAdapter.CanvasView> Targets(FunctionInvocation invocation)
  {
    var arguments = invocation.Arguments;
    var surfaceId = arguments[LibraryProperty.SurfaceId] is null && invocation.Binding is { } binding
      ? binding.Surface.SurfaceId
      : RequiredText(arguments, LibraryProperty.SurfaceId);
    return canvases.Find(surfaceId, RequiredText(arguments, LibraryProperty.ComponentId));
  }

  private JsonObject BuildDefinition()
  {
    var properties = new JsonObject
    {
      [LibraryProperty.SurfaceId] = new JsonObject { ["type"] = "string", ["description"] = "The surface of the canvas. A component on the same surface may leave it out." },
      [LibraryProperty.ComponentId] = new JsonObject { ["type"] = "string", ["description"] = "The id of the VectorCanvas component." },
    };
    var required = new JsonArray(LibraryProperty.ComponentId);
    foreach (var (name, schema) in ExtraArguments)
    {
      properties[name] = schema.DeepClone();
      required.Add(name);
    }

    return new JsonObject
    {
      ["type"] = "object",
      ["description"] = Description,
      ["returnType"] = "boolean",
      ["properties"] = new JsonObject
      {
        [A2UIConstants.CallDirective] = new JsonObject { ["const"] = Name },
        ["args"] = new JsonObject { ["type"] = "object", ["properties"] = properties, ["required"] = required, ["unevaluatedProperties"] = false },
      },
      ["required"] = new JsonArray(A2UIConstants.CallDirective, "args"),
    };
  }
}

public sealed class ZoomToFitFunction(VectorCanvasViewRegistry canvases) : VectorCanvasFunction(canvases)
{
  public override string Name => "zoomToFit";

  protected override string Description => "Shows the whole picture of a VectorCanvas and keeps its rotation. Returns true when a canvas zoomed.";

  protected override bool Apply(VectorCanvasView view, JsonObject arguments)
  {
    if (view.Document is null)
    {
      return false;
    }

    view.ZoomToFit();
    return true;
  }
}

public sealed class ZoomToElementFunction(VectorCanvasViewRegistry canvases) : VectorCanvasFunction(canvases)
{
  public override string Name => "zoomToElement";

  protected override string Description => "Fits one SVG element of a VectorCanvas by its id. Returns false when the canvas has no such element or no size yet.";

  protected override IReadOnlyList<(string Name, JsonObject Schema)> ExtraArguments =>
    [(LibraryProperty.ElementId, new JsonObject { ["type"] = "string", ["description"] = "The id of the SVG element." })];

  protected override bool Apply(VectorCanvasView view, JsonObject arguments) => view.ZoomToElement(RequiredText(arguments, LibraryProperty.ElementId));
}

public sealed class ZoomToRectFunction(VectorCanvasViewRegistry canvases) : VectorCanvasFunction(canvases)
{
  public override string Name => "zoomToRect";

  protected override string Description => "Fits a rectangle in picture units on a VectorCanvas. Returns false when the canvas has no picture or no size yet.";

  protected override IReadOnlyList<(string Name, JsonObject Schema)> ExtraArguments =>
  [
    (LibraryProperty.X, NumberArgument("The left edge in picture units.")),
    (LibraryProperty.Y, NumberArgument("The top edge in picture units.")),
    (LibraryProperty.Width, NumberArgument("The width in picture units; more than 0.")),
    (LibraryProperty.Height, NumberArgument("The height in picture units; more than 0.")),
  ];

  protected override bool Apply(VectorCanvasView view, JsonObject arguments) =>
    view.ZoomToRect(SKRect.Create(
      RequiredNumber(arguments, LibraryProperty.X),
      RequiredNumber(arguments, LibraryProperty.Y),
      RequiredNumber(arguments, LibraryProperty.Width),
      RequiredNumber(arguments, LibraryProperty.Height)));
}
