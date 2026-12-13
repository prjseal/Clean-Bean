# Public access rules created while a new site takes its first requests can be missing from the cache until a restart

**Target repository:** umbraco/Umbraco-CMS
**Seen on:** Umbraco 17.5.1, SQLite, macOS, .NET 10. Not seen on 19.0.0 in the same test
**Status:** not filed. Still there on 17.8.3: the workaround had to repair the cache in 3 of 6 first boots

## What happens

A handler for `UmbracoApplicationStartedNotification` protects five pages with
`IPublicAccessService.CreateAsync`, one after another. Each call succeeds. All
five rules are in `umbracoAccess` and `umbracoAccessRule`.

About one first boot in three, some of the five pages are then served to
anonymous visitors. In one run the first two were protected and the last three
were open. In another only the last one was open. The pages stay open until the
site is restarted.

This is a security fault: pages meant for members are public, with nothing in
the log to say so.

## What shows it is the cache

On a site in this state, straight after the rules were created:

- the database has all five rules,
- `IPublicAccessService.GetEntryByContentKeyWithoutAncestorsAsync(key)` returns
  nothing for the open pages,
- clearing the cache with
  `AppCaches.IsolatedCaches.ClearCache<PublicAccessEntry>()` makes every page
  protected again at once.

## What it looks like

This part is a guess. The public access repository caches the whole list of
entries. If a request reads the list from the database while a rule is being
created, and stores its copy after the create has refreshed the cache, the
older list wins and the new rule is missing from it.

## To reproduce

1. A new Umbraco 17.5.1 site on SQLite whose content arrives on first boot
   (uSync's first boot import, or a package migration).
2. In a handler for `UmbracoApplicationStartedNotification`, create public
   access entries for several pages with `IPublicAccessService.CreateAsync`.
3. Start the site on a new database and request the pages at once, anonymously.
   Repeat with a new database each time.

In Clean Bean's template install test this failed 6 times in 14 before the
workaround, and 0 times in 8 after it, with the workaround doing its repair in
2 of those 8.

## Expected

A rule that `CreateAsync` reports as created is applied to the next request.

## Workaround in Clean Bean

After creating the rules, `MembershipProvisioningComposer` looks the rules up
through the service 1, 5 and 15 seconds later and clears the cache if one is
missing. A page can still be open for about a second on a first boot.

## Still there on 17.9.0, and easier to hit

Umbraco 17.9.0 runs the package migration in a background service
(`UnattendedUpgradeBackgroundService`) after the site has started. Once it
finishes, Clean Bean's `UmbracoApplicationStarting` and
`UmbracoApplicationStarted` provisioning passes run at the same moment, and the
second pass's `GetEntryByContentKeyWithoutAncestorsAsync` can miss a rule the
first pass has just created. Its `CreateAsync` then fails with
`SQLite Error 19: 'UNIQUE constraint failed: umbracoAccess.nodeId'`, and Umbraco
logs the exception as an error before rethrowing it. In Clean Bean's package
install test this happened in 2 of 3 runs on 17.9.0, and in none on 17.8.3.

Workaround added for 17.9.0: the passes take turns (a static `SemaphoreSlim`),
each pass clears the `PublicAccessEntry` cache before it checks for existing
rules, and a duplicate key error on create counts as "already protected". With
all three, 6 package installs in a row logged no errors.
