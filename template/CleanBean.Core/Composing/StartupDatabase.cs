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
}
