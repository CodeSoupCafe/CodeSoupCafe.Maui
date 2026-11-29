namespace AgentUI.Sample.Chat;

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

/// <summary>One bundled chat script: the user turns, the agent answers, and the answers to actions and renderer messages.</summary>
public sealed record ChatScenario(
  string Id,
  string Title,
  IReadOnlyList<ChatTurn> Turns,
  IReadOnlyDictionary<string, ChatAnswer>? OnAction = null,
  IReadOnlyDictionary<string, ChatAnswer>? OnDeclined = null,
  ChatAnswer? OnRendererMessage = null)
{
  /// <summary>The bundled scenario ids, in picker order. A test checks that the folder holds exactly these files.</summary>
  public static readonly IReadOnlyList<string> BundledIds =
    ["text-only", "streaming-card", "tasks", "history", "gated-function", "renderer-error", "restore", "library-catalog"];

  /// <summary>The bundled file of one scenario, as the app package names it.</summary>
  public static string FileName(string id) => $"chat/{id}.json";

  /// <summary>Parses one scenario file. Throws InvalidDataException when the file is not a valid scenario.</summary>
  public static ChatScenario Parse(string json)
  {
    var scenario = JsonSerializer.Deserialize(json, ChatScenarioJsonContext.Default.ChatScenario)
      ?? throw new InvalidDataException("The scenario file is empty.");
    scenario.Validate();
    return scenario;
  }

  public static async Task<ChatScenario> ParseAsync(Stream stream, CancellationToken cancellationToken)
  {
    using var reader = new StreamReader(stream);
    return Parse(await reader.ReadToEndAsync(cancellationToken));
  }

  // A script error fails here with its place, not later as a silent gap on the device.
  private void Validate()
  {
    if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(Title) || Turns is not { Count: > 0 })
    {
      throw new InvalidDataException("A scenario needs an id, a title, and at least one turn.");
    }

    var answers = new List<(string Place, ChatAnswer? Answer)>();
    answers.AddRange(Turns.Select((turn, index) => ($"turn {index + 1}", (ChatAnswer?)turn?.Answer)));
    answers.AddRange((OnAction ?? new Dictionary<string, ChatAnswer>()).Select(entry => ($"onAction {entry.Key}", (ChatAnswer?)entry.Value)));
    answers.AddRange((OnDeclined ?? new Dictionary<string, ChatAnswer>()).Select(entry => ($"onDeclined {entry.Key}", (ChatAnswer?)entry.Value)));
    if (OnRendererMessage is not null)
    {
      answers.Add(("onRendererMessage", OnRendererMessage));
    }

    foreach (var (place, answer) in answers)
    {
      if (answer is null)
      {
        throw new InvalidDataException($"Scenario '{Id}' has no answer at {place}.");
      }

      if ((answer.Operations is { Count: > 0 } || answer.MoreOperations is { Count: > 0 } || answer.Building) && string.IsNullOrWhiteSpace(answer.Surface))
      {
        throw new InvalidDataException($"Scenario '{Id}' sends operations at {place} with no surface.");
      }
    }

    if (Turns.Any(turn => turn is null || string.IsNullOrWhiteSpace(turn.User)))
    {
      throw new InvalidDataException($"Scenario '{Id}' has a turn with no user text.");
    }
  }
}

/// <summary>One user message and the agent's answer to it.</summary>
public sealed record ChatTurn(string User, ChatAnswer Answer);

/// <summary>One agent run: text, then the surface operations, then a longer snapshot, then CUSTOM a2ui messages.</summary>
/// <param name="Text">The chat text. {name} takes a value from the action context, the function arguments, or the renderer message.</param>
/// <param name="Surface">The surface id. Its activity collects every operation sent for it, so a later answer edits an earlier surface.</param>
/// <param name="Building">Sends a status building snapshot before the painted one.</param>
/// <param name="Operations">A2UI envelopes for the first painted snapshot.</param>
/// <param name="MoreOperations">A2UI envelopes for a second, longer snapshot of the same activity.</param>
/// <param name="Messages">A2UI envelopes sent as CUSTOM a2ui events, such as callRendererFunction.</param>
/// <param name="FunctionValue">The agentFunctionResponse value, when the answer is to a callAgentFunction.</param>
public sealed record ChatAnswer(
  string? Text = null,
  string? Surface = null,
  bool Building = false,
  JsonArray? Operations = null,
  JsonArray? MoreOperations = null,
  JsonArray? Messages = null,
  JsonNode? FunctionValue = null);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, ReadCommentHandling = JsonCommentHandling.Skip)]
[JsonSerializable(typeof(ChatScenario))]
internal sealed partial class ChatScenarioJsonContext : JsonSerializerContext;
