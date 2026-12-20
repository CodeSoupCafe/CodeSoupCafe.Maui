namespace AgentUI.Sample.Planner;

using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>A task as it travels in a QR code.</summary>
public sealed record SharedTask(string RoomId, string Title, DateOnly DueDay);

/// <summary>Writes a task into the body of a signed share payload and reads it back.</summary>
public static class TaskShareCodec
{
  public static byte[] Encode(PlannerTask task)
  {
    ArgumentNullException.ThrowIfNull(task);
    return JsonSerializer.SerializeToUtf8Bytes(new SharedTask(task.RoomId, task.Title, task.DueDay), SharedTaskJsonContext.Default.SharedTask);
  }

  /// <summary>Null when the body is not a task.</summary>
  public static SharedTask? TryDecode(ReadOnlySpan<byte> body)
  {
    try
    {
      var task = JsonSerializer.Deserialize(body, SharedTaskJsonContext.Default.SharedTask);
      return string.IsNullOrWhiteSpace(task?.RoomId) || string.IsNullOrWhiteSpace(task.Title) ? null : task;
    }
    catch (JsonException)
    {
      return null;
    }
  }
}

[JsonSerializable(typeof(SharedTask))]
internal sealed partial class SharedTaskJsonContext : JsonSerializerContext;
