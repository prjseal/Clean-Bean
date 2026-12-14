# SQLite: a startup write on first boot waits 30 seconds, then fails with "database is locked"

**Target repository:** umbraco/Umbraco-CMS
**Seen on:** Umbraco 19.0.0, SQLite, macOS, .NET 11
**Status:** not filed. Worked around in Clean Bean 19.0.0

## What happens

On the first start of a site that has just run a package migration, code that
writes to the database from an `UmbracoApplicationStartingNotification` handler
sometimes stops for exactly 30 seconds and then throws:

```
Microsoft.Data.Sqlite.SqliteException (0x80004005): SQLite Error 5: 'database is locked'.
   at Umbraco.Cms.Persistence.Sqlite.Services.SqlitePreferDeferredTransactionsConnection.CommandWrapper.ExecuteNonQuery()
   ...
   at Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement.UserGroupRepository.PersistUpdatedItem(IUserGroup entity)
   at Umbraco.Cms.Core.Services.UserGroupService.UpdateAsync(IUserGroup userGroup, Guid userKey)
```

The very next write, made straight after the exception, succeeds at once. So
nothing is holding the lock for those 30 seconds in the ordinary sense.

The same thing happens to a `MigrationPlan` run with `Upgrader.ExecuteAsync`
from the same notification: one step fails with the lock error after 30
seconds. `ExecuteAsync` does not throw. It returns a result with
`Successful == false`, so a caller that ignores the result believes its tables
exist when they do not.

## How often

In fresh installs of the Clean Bean package into a new `dotnet new umbraco`
site, run one after another: 5 in 6 first boots with Clean Bean 19.0.0-beta02
(14 December 2026), and 6 in 6 when nothing requests the site until start-up
has finished. Never on a second boot.

## Cause

SQLite's `SQLITE_BUSY_SNAPSHOT`, confirmed on 14 December 2026 with debug
logging (`Serilog__MinimumLevel__Default=Debug`, read from
`umbraco/Logs/*.json`, which records the thread of every entry):

1. The handler's service call opens a deferred transaction and reads first
   (`UserGroupService.CreateAsync` checks the alias before it inserts). It
   takes no distributed write lock, so nothing makes the transaction a writer
   up front. The database is in WAL mode, so the read pins a snapshot.
2. In the same few milliseconds Umbraco's own start-up work commits a write
   on another thread: the database cache rebuild and the long-running
   operation tracking (`WriteLock for id -339`, KeyValues), and the server
   registration (`-331`).
3. The handler's `INSERT` now needs the write lock from a stale snapshot.
   SQLite refuses at once and for good, but Microsoft.Data.Sqlite treats it
   as an ordinary busy and retries until its 30 second command timeout.

The proof that nobody holds the lock: during the 30 second stall,
`TouchServerJob` takes `WriteLock -331` and commits without waiting. A thread
dump taken during the stall shows only the handler's thread inside SQLite.
The search index rebuild, blamed in earlier notes, does not start until two
minutes after boot.

## Expected

Either the write succeeds, or it fails at once with an error that says the
transaction must be started again. A 30 second stall during start-up, ending in
an error that a simple second attempt avoids, is the worst of both.

## To reproduce

1. `tools/build-packages.sh`
2. `tools/test-package-install.sh 8`
3. Look for an install where "site answered after" is about 41 seconds and not
   about 11. Its log is kept as `.artifacts/package-install-locked-<n>.log`.

## Workaround in Clean Bean

From 19.0.0, every start-up write runs in a transaction that takes a
distributed write lock before it reads anything, as Umbraco's own services do:
`StartupDatabase.RunAsWriterAsync` (CleanBean.Core) for the member area and
staff provisioning, and the same pattern around the café tables' migration
plan. On SQLite the write lock is an `UPDATE` of a `umbracoLock` row, so the
transaction is a writer from its first statement and the service calls inside
it join it. Fresh installs went from 5 in 6 stalling (41 seconds to the first
page) to 6 in 6 clean (11 seconds).

The retries stay, for the rarer case where the write lock itself is busy for
longer than Umbraco's lock timeout.

For the issue: `UserGroupService`, `MemberGroupService` and the migration
executor could take a write lock before their first read, and
Microsoft.Data.Sqlite (or Umbraco's SQLite connection wrapper) could fail fast
on `SQLITE_BUSY_SNAPSHOT` instead of retrying it for 30 seconds.

## Related

Clean's `umbraco-bugs/sqlite-url-rebuild-lock-race.md` describes a lock race on
first boot with a different stack (the document URL rebuild).
