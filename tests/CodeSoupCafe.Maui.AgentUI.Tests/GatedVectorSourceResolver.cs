using CodeSoupCafe.Maui.Graphics.Vector;

namespace CodeSoupCafe.Maui.AgentUI.Tests;

/// <summary>Holds every canvas load until Open, so a load that runs on another thread cannot end inside a test body.</summary>
internal sealed class GatedVectorSourceResolver(IVectorSourceResolver inner) : IVectorSourceResolver
{
  private readonly TaskCompletionSource gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public GatedVectorSourceResolver()
    : this(VectorSourceResolver.CreateDefault())
  {
  }

  // The test runner waits for every held load, so each host must call this when it is disposed.
  public void Open() => gate.TrySetResult();

  public IVectorSource Resolve(string source) => new GatedVectorSource(inner.Resolve(source), gate.Task);

  private sealed class GatedVectorSource(IVectorSource inner, Task gate) : IVectorSource
  {
    public async Task<VectorDocument> LoadAsync(CancellationToken cancellationToken)
    {
      await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
      return await inner.LoadAsync(cancellationToken).ConfigureAwait(false);
    }
  }
}
