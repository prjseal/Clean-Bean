namespace CleanBean.Core.Composing;

/// <summary>Helpers for code that writes to the database while the site starts.</summary>
public static class StartupDatabase
{
    /// <summary>
    /// SQLite reports a held write lock as error 5 (SQLITE_BUSY, "database is
    /// locked") or 6 (SQLITE_LOCKED, "database table is locked"). On a fresh
    /// install the startup rebuild of the search indexes holds it for ~30s.
    /// Matched by message so this needs no direct Microsoft.Data.Sqlite reference.
    /// </summary>
    public static bool IsLocked(Exception ex)
    {
        for (Exception? current = ex; current is not null; current = current.InnerException)
        {
            if (current is System.Data.Common.DbException && current.Message.Contains("is locked", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// True when a write failed because the row is already there: SQLite's
    /// "UNIQUE constraint failed", or SQL Server's duplicate key errors 2601 and
    /// 2627 ("Cannot insert duplicate key"). Startup code that creates something
    /// idempotently can treat this as "someone else created it first".
    /// </summary>
    public static bool IsDuplicate(Exception ex)
    {
        for (Exception? current = ex; current is not null; current = current.InnerException)
        {
            if (current is System.Data.Common.DbException
                && (current.Message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase)
                    || current.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }

        return false;
    }
}
