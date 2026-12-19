using SQLite;

namespace CodeSoupCafe.Learning;

/// <summary>Gives the host's open SQLite connection, so the learning tables live in the host's existing database file.</summary>
public interface ISqliteConnectionProvider
{
  Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken = default);
}
