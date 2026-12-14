# Troubleshooting

The problems people meet most often, and what to do about each. If yours is
not here, open an issue at <https://github.com/prjseal/Clean-Bean/issues> with
the Umbraco version, the Clean Bean version, how you installed it and the
error from the log (`umbraco/Logs/`).

## The first start

### The first start is slow, or a line in the log says "database is locked"

In Clean Bean 19.0.0-beta02 and earlier, on SQLite, the first start of a new
site usually waited about 30 seconds and logged
`SQLite Error 5: 'database is locked'` while the kit created its tables and
groups. The kit tried again and carried on, so the start finished, just more
slowly. From 19.0.0 the kit's start-up writes hold the database's write lock
from the start, which avoids it. The cause is written up in
[`umbraco-bugs/`](../umbraco-bugs/sqlite-first-boot-write-waits-30s-then-fails.md).

If you still see it on 19.0.0 or later, please open an issue with the log.

If the site does stop, start it again. The content import and the table
migrations record each step only once it has finished, so the next start picks
up where the last one stopped.

### `dotnet run` says the SDK cannot be found

Clean Bean 19 needs the .NET 11 SDK. Check with `dotnet --list-sdks`.

### The site starts but every page is a 404 or the Umbraco "no content" page

The content did not import.

- **Package install:** check the log for `CleanBean` migration errors. Make
  sure the site was new and empty, and that `CleanBean` (not only the code
  packages) was installed for the first start: the code packages do not
  carry the content.
- **Template install:** the import is uSync's `ImportOnFirstBoot`, which is in
  `appsettings.Development.json`. Check that the site ran with
  `ASPNETCORE_ENVIRONMENT=Development` for its first start, or import from
  **Settings, uSync** in the backoffice.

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

### Search finds pages but no menu items

Menu items live in the Library, and search reaches them through the pages
that use them. That needs `Umbraco:CMS:Indexing:IndexExternalBlockElements`,
which the kit turns on unless you set it yourself. If you set it to `false`,
menu items cannot be found. After changing it, rebuild the search indexes
from the **Settings** section of the backoffice.

## Headless

### The Next.js site never refreshes

Check, in order: `NextJs:Revalidate:Enabled` is `true`; `WebHookSecret` has a
value on the Umbraco site and the same value on the Next.js site;
`WebHookUrls` is a JSON array written as a string; the Umbraco server can
reach the Next.js address. The Umbraco log records each message it sends, and why a send failed.

### The browser cannot call the API (a CORS error)

The headless API sends no CORS headers. Call it from your front end's server
(as the Next.js demo does), or add a CORS policy for your own origin.
