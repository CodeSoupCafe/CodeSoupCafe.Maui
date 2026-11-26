namespace CodeSoupCafe.Maui.AgentUI.Hosting;

using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using CodeSoupCafe.A2UI.Core;
using CodeSoupCafe.A2UI.Core.Catalogs;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Catalog;
using CodeSoupCafe.Maui.AgentUI.Transports;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>One agent conversation: the processor, the catalog, and one ordered queue per surface. Surfaces never wait for each other.</summary>
public sealed class A2UISession : IAsyncDisposable
{
  // Function messages name no surface, so they share one ordered queue.
  private const string FunctionQueueKey = "";

  private readonly ConcurrentDictionary<string, OrderedQueue> queues = new(StringComparer.Ordinal);
  private readonly CancellationTokenSource lifetime = new();
  private readonly ILogger<A2UISession> logger;
  private IA2UITransport? transport;

  /// <summary>An action gate, when given, approves each user action before it is sent or run.</summary>
  public A2UISession(A2UIProcessor processor, IComponentAdapterRegistry registry, ILoggerFactory? loggerFactory = null, IActionGate? actionGate = null)
  {
    Processor = processor ?? throw new ArgumentNullException(nameof(processor));
    Registry = registry ?? throw new ArgumentNullException(nameof(registry));
    LoggerFactory = loggerFactory ?? NullLoggerFactory.Instance;
    logger = LoggerFactory.CreateLogger<A2UISession>();
    var actionLogger = LoggerFactory.CreateLogger<IActionHandler>();
    IActionHandler handler = new SessionActionHandler(this, actionLogger);
    if (actionGate is not null)
    {
      handler = new ActionGateDecorator(handler, actionGate, actionLogger);
    }

    ActionHandler = new ActionDiagnosticsDecorator(handler, actionLogger);
  }

  /// <summary>Raised for every message to the agent, before the transport sends it. On the thread that sends.</summary>
  public event EventHandler<RendererToAgentEnvelope>? MessageSent;

  public A2UIProcessor Processor { get; }

  public IComponentAdapterRegistry Registry { get; }

  public ILoggerFactory LoggerFactory { get; }

  /// <summary>The action chain: diagnostics, then the gate when there is one, then the run.</summary>
  public IActionHandler ActionHandler { get; }

  /// <summary>Every catalog id that has a component or a function registered.</summary>
  public IReadOnlyList<string> CatalogIds =>
    Registry.Registered.Select(entry => entry.CatalogId)
      .Concat(Processor.Resolver.Functions.Registered.Select(entry => entry.CatalogId))
      .Distinct(StringComparer.Ordinal)
      .ToArray();

  /// <summary>The catalog definition of one catalog id, from its registered adapters and functions.</summary>
  public JsonObject CatalogSchema(string catalogId) => CatalogSchemaWriter.Write(ContentOf(catalogId));

  /// <summary>The registered adapters and functions of one catalog id, the input of every catalog schema.</summary>
  public CatalogContent ContentOf(string catalogId) =>
    new(
      catalogId,
      Registry.Registered.Where(entry => entry.CatalogId == catalogId).ToDictionary(entry => entry.Adapter.ComponentName, entry => entry.Adapter.Schema, StringComparer.Ordinal),
      Processor.Resolver.Functions.Registered.Where(entry => entry.CatalogId == catalogId).Select(entry => entry.Function).ToArray());

  /// <summary>Every registered component and renderer-callable function as one self-contained $defs map, for a decoder that writes components.</summary>
  public JsonObject DecoderDefinitions() => CatalogSchemaWriter.WriteDecoderDefinitions(CatalogIds.Select(ContentOf).ToArray());

  /// <summary>Every registered component with its required properties only, no notes and no functions: the first of two decode passes.</summary>
  public JsonObject BaseDefinitions() => CatalogSchemaWriter.WriteBaseDefinitions(CatalogIds.Select(ContentOf).ToArray());

  /// <summary>The a2uiRendererCapabilities payload. Catalogs other than the basic one go inline only when the agent accepts inline catalogs.</summary>
  public JsonObject Capabilities(bool agentAcceptsInlineCatalogs)
  {
    var catalogIds = CatalogIds;
    var inline = agentAcceptsInlineCatalogs
      ? catalogIds.Where(catalogId => catalogId != A2UIConstants.BasicCatalogId).Select(CatalogSchema).ToArray()
      : [];
    return RendererCapabilities.Build(catalogIds, inline);
  }

  /// <summary>Reads the transport to its end. Each envelope goes to its surface queue. Returns when every read envelope is applied.</summary>
  public async Task RunAsync(IA2UITransport agentTransport, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(agentTransport);
    transport = agentTransport;
    var lastApplied = new Dictionary<string, Task>(StringComparer.Ordinal);
    await foreach (var envelope in agentTransport.ReadAsync(cancellationToken))
    {
      var queueKey = envelope.TargetSurfaceId ?? FunctionQueueKey;
      lastApplied[queueKey] = Enqueue(queueKey, envelope);
    }

    await Task.WhenAll(lastApplied.Values);
  }

  /// <summary>Queues one envelope on its surface. The task completes when the envelope is applied and its reply is sent.</summary>
  public Task ApplyAsync(AgentToRendererEnvelope envelope)
  {
    ArgumentNullException.ThrowIfNull(envelope);
    return Enqueue(envelope.TargetSurfaceId ?? FunctionQueueKey, envelope);
  }

  /// <summary>Sends a message to the agent through the running transport.</summary>
  public async Task SendAsync(RendererToAgentEnvelope message, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(message);
    MessageSent?.Invoke(this, message);
    if (transport is not { } current)
    {
      logger.LogWarning("[A2UI] No transport is running, so a message to the agent was not sent");
      return;
    }

    await current.SendAsync(message, cancellationToken);
  }

  public async ValueTask DisposeAsync()
  {
    foreach (var queue in queues.Values)
    {
      queue.Complete();
    }

    await Task.WhenAll(queues.Values.Select(queue => queue.Completion));
    lifetime.Cancel();
    lifetime.Dispose();
  }

  private Task Enqueue(string queueKey, AgentToRendererEnvelope envelope) =>
    queues.GetOrAdd(queueKey, _ => new OrderedQueue(this)).Post(envelope);

  private async Task ApplyOneAsync(AgentToRendererEnvelope envelope)
  {
    try
    {
      if (await Processor.ProcessAsync(envelope, lifetime.Token) is { } reply)
      {
        await SendAsync(reply, lifetime.Token);
      }
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      logger.LogError(exception, "[A2UI] Failed to apply an envelope for {SurfaceId}", envelope.TargetSurfaceId);
      await SendAsync(RendererToAgentEnvelope.ForError(A2UIErrorCodes.ExecutionError, exception.Message, envelope.TargetSurfaceId), lifetime.Token);
    }
  }

  // A single reader applies the envelopes in arrival order. It waits on the channel, so an idle queue uses no CPU.
  private sealed class OrderedQueue
  {
    private readonly A2UISession owner;
    private readonly Channel<(AgentToRendererEnvelope Envelope, TaskCompletionSource Applied)> channel =
      Channel.CreateUnbounded<(AgentToRendererEnvelope, TaskCompletionSource)>(new UnboundedChannelOptions { SingleReader = true });

    public OrderedQueue(A2UISession owner)
    {
      this.owner = owner;
      Completion = Task.Run(ReadAsync);
    }

    public Task Completion { get; }

    public Task Post(AgentToRendererEnvelope envelope)
    {
      var applied = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
      if (!channel.Writer.TryWrite((envelope, applied)))
      {
        applied.SetException(new ObjectDisposedException(nameof(A2UISession)));
      }

      return applied.Task;
    }

    public void Complete() => channel.Writer.TryComplete();

    // A failure is logged and the queue goes on, so one bad envelope or a broken send never stops the surface.
    private async Task ReadAsync()
    {
      await foreach (var (envelope, applied) in channel.Reader.ReadAllAsync())
      {
        try
        {
          await owner.ApplyOneAsync(envelope);
        }
        catch (Exception exception)
        {
          owner.logger.LogError(exception, "[A2UI] The queue of {SurfaceId} could not apply or answer an envelope", envelope.TargetSurfaceId);
        }
        finally
        {
          applied.TrySetResult();
        }
      }
    }
  }
}
