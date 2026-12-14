using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Scoping;

namespace CleanBean.Core.Composing;

/// <summary>Helpers for code that writes to the database while the site starts.</summary>
public static class StartupDatabase
{
    /// <summary>
    /// Runs <paramref name="work"/> in one transaction that is a writer from
    /// its first statement.
    /// </summary>
    /// <remarks>
    /// On SQLite (WAL mode) a transaction that reads first and writes later
    /// fails if another connection commits in between: its read snapshot is
    /// stale, so SQLite answers "busy" until the transaction starts again.
    /// Microsoft.Data.Sqlite retries that for its whole 30 second command
    /// timeout before it throws "database is locked". Straight after a first
    /// boot Umbraco's own background work (the cache rebuild, long-running
    /// operation tracking, server registration) commits often, so a startup
    /// step that checks "does this exist?" and then creates it hit exactly
    /// that, and the site took 30 seconds longer to come up.
    ///
    /// Taking a distributed write lock first is what Umbraco's own services
    /// do: on SQLite it is an UPDATE of a umbracoLock row, so the transaction
    /// holds the write lock before it reads anything, and the services
    /// called inside join it. Any lock row would do; KeyValues is the one
    /// Umbraco's own startup bookkeeping takes, so this queues behind that.
    /// </remarks>
    public static async Task RunAsWriterAsync(ICoreScopeProvider scopeProvider, Func<Task> work)
    {
        using ICoreScope scope = scopeProvider.CreateCoreScope();
        scope.WriteLock(Constants.Locks.KeyValues);
        await work();
        scope.Complete();
    }

    /// <summary>
    /// SQLite reports a held write lock as error 5 (SQLITE_BUSY, "database is
    /// locked") or 6 (SQLITE_LOCKED, "database table is locked"), and the
    /// distributed write lock above times out with a
    /// DistributedWriteLockTimeoutException if another writer keeps it.
    /// Matched by type name and message so this needs no direct
    /// Microsoft.Data.Sqlite reference.
    /// </summary>
    public static bool IsLocked(Exception ex)
    {
        for (Exception? current = ex; current is not null; current = current.InnerException)
        {
            if (current is System.Data.Common.DbException && current.Message.Contains("is locked", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (current.GetType().Name == "DistributedWriteLockTimeoutException")
            {
                return true;
            }
        }

        return false;
    }
}
