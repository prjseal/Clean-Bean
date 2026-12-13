# SQLite: a write on first boot can stop a new site for good

**Target repository:** umbraco/Umbraco-CMS
**Seen on:** Umbraco 17.5.1, SQLite, macOS, .NET 10
**Status:** not filed. Seen on 17.5.1. The kit now targets 17.8.3, and the fault has not been retested there without the workaround, so check it still happens before filing

## What happens

On the first start of a site that has just run a package migration, a
notification handler writes to the database. Two writes have done this: making
a user group with `IUserGroupService.CreateAsync`, and running a small
`MigrationPlan` that creates a table. Now and then (twice in 13 first boots
here) the site then never answers a request. It is listening, but every
request waits. Nothing is logged for minutes, and then
background jobs start to fail with:

```
Umbraco.Cms.Core.DistributedLocking.Exceptions.DistributedWriteLockTimeoutException: Failed to acquire write lock for id: -331.
   at Umbraco.Cms.Persistence.Sqlite.Services.SqliteDistributedLockingMechanism.SqliteDistributedLock.ObtainWriteLock()
   ...
   at Umbraco.Cms.Core.Services.Implement.ServerRegistrationService.TouchServer(String serverAddress, TimeSpan staleTimeout)
```

The site stayed like this for more than eight minutes before it was stopped.
Only a restart clears it.

## The two threads, first case: a user group and the search index

A `dotnet-stack report` of the stuck process shows two threads, each inside
`Microsoft.Data.Sqlite.SqliteDataReader.NextResult()`, which is where
Microsoft.Data.Sqlite waits and tries again when SQLite says a table is locked.

The writer, in a transaction:

```
Microsoft.Data.Sqlite.SqliteDataReader.NextResult
Umbraco.Cms.Infrastructure.Persistence.FaultHandling.FaultHandlingDbCommand.ExecuteNonQuery
UserGroupRepository+UserGroupWithUsersRepository.RemoveAll
UserGroupRepository+UserGroupWithUsersRepository.PersistNewItem
UserGroupRepository.AddOrUpdateGroupWithUsers
Umbraco.Cms.Core.Services.UserGroupService.CreateAsync
(the notification handler)
```

The reader, on the background queue:

```
Microsoft.Data.Sqlite.SqliteDataReader.NextResult
Umbraco.Cms.Infrastructure.Persistence.FaultHandling.FaultHandlingDbCommand.ExecuteDbDataReader
UserRepository.PerformGetReferencedDtos
UserRepository.GetDtosWith
UserRepository.PerformGetByQuery
Umbraco.Cms.Core.Security.BackOfficeUserReader.GetManyById
Umbraco.Cms.Core.Services.UserService.GetUsersById
Umbraco.Extensions.UserServiceExtensions.GetProfilesById
Umbraco.Cms.Infrastructure.Examine.ContentValueSetBuilder.GetValueSets
ExamineUmbracoIndexingHandler+DeferredReIndexForContent
Umbraco.Cms.Infrastructure.HostedServices.QueuedHostedService
```

Every other waiting thread (routing a request, the instruction job, telemetry)
is queued behind these two.

## Second case: a migration plan and page requests

The writer, a migration step inside the plan's scope:

```
Umbraco.Cms.Infrastructure.Persistence.FaultHandling.FaultHandlingDbCommand.ExecuteNonQuery
Umbraco.Cms.Infrastructure.Migrations.Expressions.Create.Table.CreateTableOfDtoBuilder.Do
(the migration step, Create.Table<T>().Do())
Umbraco.Cms.Infrastructure.Migrations.MigrationPlanExecutor.RunScopedMigrationAsync
Umbraco.Cms.Infrastructure.Migrations.Upgrade.Upgrader.ExecuteAsync
```

The log's last line from it is "Create table:", and nothing follows. Eight
request threads wait here:

```
Microsoft.Data.Sqlite.SqliteDataReader.NextResult
Umbraco.Cms.Infrastructure.HybridCache.Persistence.DatabaseCacheRepository.GetContentSourceDto
Umbraco.Cms.Infrastructure.HybridCache.Services.DocumentCacheService.GetNodeAsync
Umbraco.Cms.Infrastructure.HybridCache.DocumentCache.GetById
Umbraco.Cms.Core.Routing.ContentFinderByUrlNew.FindContent
```

On 19.0.0 the same migration plan in the same place waits 30 seconds and then
fails with "database is locked", which a caller can answer by trying again. On
17.5.1 it was still waiting after two and a half minutes.

## What it looks like

This part is a reading of the stacks, not something proven. Umbraco's SQLite
connection uses the shared cache, where locks are held per table. The writer
has inserted into `umbracoUserGroup` and now wants `umbracoUser2UserGroup`. The
reader, inside its own scope, has read `umbracoUser2UserGroup` and now wants
`umbracoUserGroup`. Each holds the table the other needs. SQLite reports this
at once as a locked table, and each side waits and tries again without giving
up what it holds, so neither ever gets through.

It may be the same fault as
[the 30 second wait on 19](sqlite-first-boot-write-waits-30s-then-fails.md),
seen from a different angle.

## To reproduce

1. `dotnet new umbraco` with SQLite and an unattended install.
2. Add a package with a package migration that imports and publishes about 180
   content nodes.
3. In a handler for `UmbracoApplicationStartingNotification` or
   `UmbracoApplicationStartedNotification`, call
   `IUserGroupService.CreateAsync` for a new group.
4. Start the site on a new database. Repeat with a new database each time.

It showed on the tenth first boot in a row.

## Expected

One of the two gives way, or fails with an error after a bounded wait. A site
should not stop answering for good.

## Workaround in Clean Bean

The user group is created from a job put on `IBackgroundTaskQueue`. The index
is filled from that same queue, which runs one job at a time, so the two cannot
overlap. See `CafeStaffProvisioningComposer`.

The tables are no longer made by a migration plan on the 17 branch.
`CafeTablesMigrationHandler` runs the installer's own create statements one at
a time on a database of its own, outside any transaction. A statement that has
to wait then holds nothing, so nothing can be waiting on it.
