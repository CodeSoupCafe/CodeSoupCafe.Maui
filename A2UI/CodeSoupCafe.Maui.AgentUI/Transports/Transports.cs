namespace CodeSoupCafe.Maui.AgentUI.Transports;

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using CodeSoupCafe.A2UI.Core.Protocol;

/// <summary>Carries A2UI envelopes between the agent and the renderer (Bridge). The renderer never sees HTTP or a model.</summary>
public interface IA2UITransport
{
  /// <summary>Agent envelopes in arrival order. The sequence ends when the agent stream ends.</summary>
  IAsyncEnumerable<AgentToRendererEnvelope> ReadAsync(CancellationToken cancellationToken);

  Task SendAsync(RendererToAgentEnvelope message, CancellationToken cancellationToken);
}

/// <summary>An agent in the same process. The app posts envelopes; renderer messages go to the delegate.</summary>
public sealed class InProcessA2UITransport(Func<RendererToAgentEnvelope, CancellationToken, Task> sendToAgent) : IA2UITransport
{
  private readonly Channel<AgentToRendererEnvelope> incoming =
    Channel.CreateUnbounded<AgentToRendererEnvelope>(new UnboundedChannelOptions { SingleReader = true });

  public ValueTask PostAsync(AgentToRendererEnvelope envelope, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(envelope);
    return incoming.Writer.WriteAsync(envelope, cancellationToken);
  }

  /// <summary>Parses and posts one JSON envelope. Throws A2UIProtocolException when it is not valid v1.0.</summary>
  public ValueTask PostJsonAsync(string json, CancellationToken cancellationToken) =>
    PostAsync(AgentToRendererEnvelope.Parse(json), cancellationToken);

  /// <summary>Ends the agent stream, so RunAsync returns after the queued envelopes apply.</summary>
  public void Complete() => incoming.Writer.TryComplete();

  public IAsyncEnumerable<AgentToRendererEnvelope> ReadAsync(CancellationToken cancellationToken) =>
    incoming.Reader.ReadAllAsync(cancellationToken);

  public Task SendAsync(RendererToAgentEnvelope message, CancellationToken cancellationToken) =>
    sendToAgent(message, cancellationToken);
}

/// <summary>Replays a recorded JSONL agent stream, one envelope per line. Renderer messages are kept, because no agent listens.</summary>
public sealed class JsonlReplayA2UITransport(Func<CancellationToken, Task<Stream>> openStream) : IA2UITransport
{
  private readonly ConcurrentQueue<RendererToAgentEnvelope> sent = new();

  /// <summary>Raised for each renderer message, on the thread that sends it.</summary>
  public event EventHandler<RendererToAgentEnvelope>? Sent;

  public IReadOnlyCollection<RendererToAgentEnvelope> SentMessages => sent;

  /// <summary>A bad line stops the replay with its line number. A recording must be valid.</summary>
  public async IAsyncEnumerable<AgentToRendererEnvelope> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
  {
    await using var stream = await openStream(cancellationToken);
    using var reader = new StreamReader(stream);
    var lineNumber = 0;
    while (await reader.ReadLineAsync(cancellationToken) is { } line)
    {
      lineNumber++;
      if (string.IsNullOrWhiteSpace(line))
      {
        continue;
      }

      AgentToRendererEnvelope envelope;
      try
      {
        envelope = AgentToRendererEnvelope.Parse(line);
      }
      catch (A2UIProtocolException exception)
      {
        throw new InvalidDataException($"Line {lineNumber} of the recording is not a valid A2UI envelope: {exception.Message}", exception);
      }

      yield return envelope;
    }
  }

  public Task SendAsync(RendererToAgentEnvelope message, CancellationToken cancellationToken)
  {
    sent.Enqueue(message);
    Sent?.Invoke(this, message);
    return Task.CompletedTask;
  }
}
