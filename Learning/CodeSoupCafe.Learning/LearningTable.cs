using System.Globalization;
using SQLite;

namespace CodeSoupCafe.Learning;

/// <summary>Opens the host's connection once and makes the table of <typeparamref name="TRow"/> in the host's database file.</summary>
internal sealed class LearningTable<TRow>(ISqliteConnectionProvider connectionProvider)
  where TRow : new()
{
  private readonly ISqliteConnectionProvider connectionProvider = connectionProvider ?? throw new ArgumentNullException(nameof(connectionProvider));
  private readonly SemaphoreSlim initializeGate = new(1, 1);
  private SQLiteAsyncConnection? connection;

  public async Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken)
  {
    if (connection is not null)
      return connection;

    await initializeGate.WaitAsync(cancellationToken);
    try
    {
      if (connection is not null)
        return connection;

      var opened = await connectionProvider.GetConnectionAsync(cancellationToken);
      await opened.CreateTableAsync<TRow>();
      connection = opened;
      return opened;
    }
    finally
    {
      initializeGate.Release();
    }
  }
}

/// <summary>UTC round-trip ("O") text, as every learning table stores a time.</summary>
internal static class UtcTimestamp
{
  private const string Format = "O";

  public static string Now(TimeProvider timeProvider) =>
    timeProvider.GetUtcNow().UtcDateTime.ToString(Format, CultureInfo.InvariantCulture);

  public static DateTime Parse(string value) =>
    DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToUniversalTime();
}
