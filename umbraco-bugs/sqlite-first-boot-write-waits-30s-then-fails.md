# SQLite: a startup write on first boot waits 30 seconds, then fails with "database is locked"

**Target repository:** umbraco/Umbraco-CMS
**Seen on:** Umbraco 19.0.0, SQLite, macOS, .NET 11
**Status:** not filed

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
site, run one after another: between 1 in 8 and 5 in 6 first boots, depending on
how many writes the handlers make. Never on a second boot.

## What it looks like

This has the shape of SQLite's `SQLITE_BUSY_SNAPSHOT`. Umbraco opens deferred
transactions on SQLite. A deferred transaction that has read, and then tries to
write after another connection has committed, can never get the write lock: its
snapshot is stale. Waiting does not help, but the command is retried until the
30 second timeout runs out. Something in the background commits a write just
after the package migration finishes (the log shows the published content cache
refresh and the cache rebuild at that moment), and the startup handler's
transaction is caught between its read and its write.

This is a reading of the symptoms, not a proven cause.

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

- `CafeTablesMigrationHandler` (CleanBean.Core) checks the upgrader's result and
  runs the plan again on a lock error. It throws if the plan still fails.
- `MembershipProvisioningHandler` (CleanBean.Membership) tries again straight
  away on a lock error, then leaves it to its second pass after the site starts. Doing this work only after the site has started is worse: on a site made from the template the search index rebuild is then running, and the write stalls on most first boots.
- `CafeStaffProvisioningHandler` (CleanBean.Backoffice) does the same.

Every install ends up correct. An unlucky first boot still takes 30 seconds
longer than it should.

## Related

Clean's `umbraco-bugs/sqlite-url-rebuild-lock-race.md` describes a lock race on
first boot with a different stack (the document URL rebuild).
