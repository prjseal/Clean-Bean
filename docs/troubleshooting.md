# Troubleshooting

The problems people meet most often, and what to do about each. If yours is
not here, open an issue at <https://github.com/prjseal/Clean-Bean/issues> with
the Umbraco version, the Clean Bean version, how you installed it and the
error from the log (`umbraco/Logs/`).

## The first start

### The log says "database is locked" on the first start

On SQLite, the first start of a new site is busy: Umbraco rebuilds the search
index and imports the content while the kit creates its tables and groups. A
write from the kit can then meet a locked database. Each of the kit's start-up
steps tries again and logs a warning when it does, for example
`Creating the café table '...' hit a locked database (attempt 1 of 5); trying again.`
or `Membership provisioning hit a locked database ... retrying`. A warning
followed by the step finishing is harmless. The cause is written up in
[`umbraco-bugs/`](../umbraco-bugs/sqlite-first-boot-write-waits-30s-then-fails.md).

If a step runs out of attempts, the log has an error such as
`The café tables could not be created` or `Membership provisioning failed`.
Start the site again: the tables, the member group, the page protection and
the staff group are all checked on every start, and whatever is missing is
made then.

### The first start never finishes: the site listens but no page loads

On Umbraco 17 and SQLite, a write on the first start could leave a new site
waiting for ever, with nothing in the log for minutes. The kit avoids the two
writes that did it: it creates the café tables outside any transaction (not
with a migration plan, as on Umbraco 19), and it makes the Café staff group on
Umbraco's background queue, so it cannot overlap the search index rebuild.
See [`umbraco-bugs/`](../umbraco-bugs/sqlite-first-boot-deadlock-on-17.md).

If it happens to you, stop the site and start it again, then open an issue
with the log.

### A member page is open to visitors after the first start

On Umbraco 17 the rules that protect the member pages can be missing from
Umbraco's cache on a first start, although they are in the database, so a
member page is served to anyone until a restart. The kit checks the cache a
few seconds after it protects the pages and clears it if a rule is missing,
logging `the in-memory list of protected pages was out of date, so it was
cleared`. See
[`umbraco-bugs/`](../umbraco-bugs/protected-pages-cache-misses-new-rules-on-17.md).

If a member page is still open, restart the site, and check in the backoffice
that the page has **Public access** set to the Customers group.

### `dotnet run` says the SDK cannot be found

Clean Bean 17 needs the .NET 10 SDK. Check with `dotnet --list-sdks`. Run the
site on the .NET 10.0.16 runtime or later (`dotnet --list-runtimes`).

### The site starts but every page is a 404 or the Umbraco "no content" page

The content did not import.

- **Package install:** check the log for `CleanBean` migration errors. Make
  sure the site was new and empty, and that `CleanBean` (not only the code
  packages) was installed for the first start: the code packages do not
  carry the content.
- **Template install:** the import is uSync's `ImportOnFirstBoot`, which is in
  `appsettings.Development.json`. Check that the site ran with
  `ASPNETCORE_ENVIRONMENT=Development` for its first start, or import from
  **Settings, uSync** in the backoffice. The files are in
  `MyCafe.Site/uSync/v17/`.
- **Template install, every page a 404 although the content is there:** the
  17 uSync files keep English (United States) beside English (United
  Kingdom). If the folder holds a delete marker for en-US, a first boot
  import can leave every page a 404 until a restart. Keep
  `uSync/v17/Languages/en-us.config` as it ships. See
  [`umbraco-bugs/`](../umbraco-bugs/usync-first-boot-import-deleting-default-language-breaks-routing.md).

### A page fails with "no such column" after switching branches

The SQLite database in `umbraco/Data/` belongs to the Umbraco version that
made it. If you switch a working copy between Umbraco majors (for example
between `main` and `dev/v17`), delete `umbraco/Data/` (or run
`tools/reset-site.sh` in the Clean Bean repository) so the next start is a
fresh install.

### The build warns NU1903 about a vulnerable package

The kit references fixed versions of the libraries Umbraco brings in with
known advisories, so a Clean Bean site should build without NU1903 warnings.
If you see one, check that every Clean Bean package is on the same, latest
version. A warning for a package your own code adds is yours to update.

## Views and styles

### My changes to a view disappear when I build

You still have the `CleanBean` package, which copies its views into your site
before every build. Swap to the code packages, or set
`<CleanBeanSkipCopy>true</CleanBeanSkipCopy>`. See
[Keeping your changes](customising.md#keeping-your-changes).

### The site has no styles

The page links to `/clean-bean/style.css`. Check that
`wwwroot/clean-bean/style.css` exists in your site. In a package install it is
copied on build: build once with the `CleanBean` package installed. If you
deploy by publishing, check the folder is in the publish output.

## Members

### Registration says the password is not allowed

The kit asks for eight characters with a letter and a number. If you have
set `Umbraco:CMS:Security:MemberPassword` yourself, your rules apply instead,
and the form's hints no longer match them. Either remove your setting or
change the form's hints to match.

### Password reset emails never arrive

Set up SMTP (`Umbraco:CMS:Global:Smtp`). The forgotten password page always
says "check your email", so it gives no sign that sending failed: look in the
log. Set `Umbraco:CMS:WebRouting:UmbracoApplicationUrl` so the link in the
email points at the public site, not an internal address.

### "Too many attempts from this connection"

The member forms allow five posts a minute per visitor by default. Behind a
proxy or load balancer, every visitor can appear to come from the same address
and share one limit. Behind Cloudflare, set
`Cafe:RateLimits:TrustCloudflare` to `true`. Behind another proxy, configure
ASP.NET Core's forwarded headers so the real address reaches the site. You can
also raise the limits: see [Configuration](configuration.md#rate-limits).

### A member is locked out

After five wrong passwords a member is locked out for ten minutes. To unlock
them sooner, open the member in the backoffice and untick **Locked out**.

## The Café section

### I cannot see the Café section

Your user group needs the section. Administrators get it from the kit on
start. For any other group, tick **Café** in the group's sections in
**Users, User groups**, or put the user in **Café staff**.

### The Orders or Messages dashboard shows an error

Its API answers 403 to users without the Café section and 401 when the
backoffice login has expired. Log out and back in. If it persists, check the
log for errors from `CafeInboxController`.

## Search

### Search finds pages but no menu items, or "cafe" does not find "café"

Search reads Examine's External index. Menu items are nodes in the Menu Items
folder, so they are in that index like the pages. An item is only found once
it is published and picked into a category on the published Menu page.

The kit gives the External index an analyzer that ignores accents. A site
that already had an index before you added the kit (or upgraded to a version
with this change) keeps its old index until it is rebuilt: in the
**Settings** section open the **Examine Management** dashboard and rebuild
**ExternalIndex**.

## Headless

### The Next.js site never refreshes

Check, in order: `NextJs:Revalidate:Enabled` is `true`; `WebHookSecret` has a
value on the Umbraco site and the same value on the Next.js site;
`WebHookUrls` is a JSON array written as a string; the Umbraco server can
reach the Next.js address. The Umbraco log records each message it sends, and why a send failed.

### The browser cannot call the API (a CORS error)

The headless API sends no CORS headers. Call it from your front end's server
(as the Next.js demo does), or add a CORS policy for your own origin.
