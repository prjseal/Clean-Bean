# Clean Bean starter kit

The Clean Bean coffee shop site as an installable Umbraco starter kit, laid out
like `prjseal/Clean`. The agreed plan is `plans/clean-bean-starter-kit-plan.md`;
its section 9 holds the owner's decisions.

- `main` is Umbraco 19 (net11.0, uSync 19, `uSync/v19/`).
- `dev/v17` is Umbraco 17 (net10.0, uSync 17, `uSync/v17/`). It is long lived
  and never merged to `main`.

British English in all documents, and no em or en dashes.

## Projects (`template/`)

| Project | Job |
|---|---|
| `CleanBean` | The installable package: build targets, the package import plan and the embedded `package.zip`. Not part of the template |
| `CleanBean.Site` | The dev site and what the template creates. uSync is its source of truth |
| `CleanBean.Core` | Contact form, site search, security headers, rate limiting, the café tables |
| `CleanBean.Membership` | Member forms: register, log in, password reset, usual order, orders, messages |
| `CleanBean.Backoffice` | The Café section and authenticator app 2FA (a Razor class library) |
| `CleanBean.Headless` | The headless API and Next.js revalidation |
| `CleanBean.Models` | Committed Models Builder output |

`CleanBean.sln` has all seven. `CleanBean.Template.sln` leaves out the package
project and is what a template user gets.

## Rules that are easy to break

- **Core, Membership, Backoffice and Headless must not reference generated
  models.** In a package install the models are generated inside the host
  site. Read content by alias (`SiteContent.Aliases`). Only views and
  `CleanBean.Site` may use the models.
- **Nothing a package install needs may live only in `Program.cs` or
  `appsettings.json`.** Register it in a composer in a library project, with a
  default in code.
- **The template renames `CleanBean` (and `cleanbean`) everywhere** except in
  `uSync/` and `wwwroot/`. So anything that must keep its name after a rename
  (config sections, section and dashboard aliases, API names, plugin folders,
  database tables) is called `Cafe...`, never `CleanBean...`.
  `tools/test-template-install.sh` fails if the name survives anywhere.
- **Views and built assets have one home**, `CleanBean.Site`. The package
  project packs them from there. Do not copy them.
- **No demo users, members, orders or messages**, and no real addresses,
  logins or secrets. The logins in `appsettings.Development.json` are local
  test values.
- **Startup database writes must survive SQLite's lock error** on first boot:
  see `umbraco-bugs/sqlite-first-boot-write-waits-30s-then-fails.md`.

## Routines

Scripts are bash and live in `tools/`. On this branch they need the .NET 10 SDK on `PATH`
(`global.json` pins it; `main` needs .NET 11), `curl`, `lsof` and `unzip`. Ports: dev site 39191 and
44391, package install test 39291 and 44491, template install test 39391 and
44591, mail sink 2525 (SMTP) and 37418 (HTTP).

| To do this | Run |
|---|---|
| Build the solution | `dotnet build template/CleanBean.sln` |
| Start the dev site | `tools/start-site.sh template/CleanBean.Site 39191 44391` |
| Stop a site | `kill $(lsof -ti tcp:39191 -sTCP:LISTEN)` (never `pkill dotnet`) |
| Cold boot the dev site from uSync | `tools/reset-site.sh`, then start it |
| Build every package into `.artifacts/nuget` | `tools/build-packages.sh [version]` |
| Test the package install | `tools/test-package-install.sh 5 --acceptance` |
| Test the template install | `tools/test-template-install.sh MyCafe --acceptance` |
| Run the acceptance suite on the dev site | see `acceptance/README.md` |
| Regenerate the models | `tools/regenerate-models.sh`, then build and commit |
| Rebuild the CSS and JavaScript | `cd frontend && npm install && npm run build`, then commit `wwwroot/clean-bean/` |

Notes:

- `build-packages.sh` deletes the dev site's database, cold boots it from
  uSync, and asks it (`PackageController`, dev site only) to export
  `template/CleanBean/Migrations/package.zip`, which is gitignored. Stop the
  dev site first.
- The install tests need `dotnet new install Umbraco.Templates::17.8.3` once,
  and `node acceptance/mail-sink.js` running for `--acceptance`.
- `test-nextjs.sh` cold boots the dev site with the revalidation hook on,
  builds and starts `nextjs/` on port 3939 and runs
  `acceptance/tests/06-headless-nextjs.spec.js`. The rest of the suite skips
  that spec, because `NEXTJS_URL` is not set.
- With `--acceptance` the install tests record: videos, screenshots and the
  HTML report go to `.artifacts/acceptance-package/` and
  `.artifacts/acceptance-template/` (`.artifacts/acceptance-nextjs/` for the
  Next.js test). Look at them before saying a backoffice change works.
- Run the package install test several times in a row (the number is the
  count). A first boot that takes about 41 seconds and not 11 hit the SQLite
  lock; its log is kept in `.artifacts/`.
- After changing a document type in the backoffice, uSync writes the change to
  `uSync/v17/`. Commit it, regenerate the models, and rebuild the packages so
  `package.zip` carries it.
- A change to what the package import does is a new step at the end of
  `StarterKitPackageMigrationPlan`. Never edit a step that has shipped.
- `tools/port-from-tutorial.sh` was the one-off port and must not be run
  again: it would overwrite everything done since. `tools/PORT-SOURCE.md`
  records the source commit.

## Umbraco 17 (this branch)

What differs from `main`, and why, is the table in section 6 of the plan. The
things a later session trips over:

- Never merge this branch to `main` or `main` into it. Carry a fix across by
  hand (cherry-pick, then check it builds).
- Menu items are content nodes (`menuItem`, in the `menuItems` folder under
  Home), not Library elements. Anything that lists pages must leave them out.
- `uSync/v17/` has no delete marker for en-US on purpose. Deleting the
  install's default language on a first boot breaks routing until a restart.
- Search is on Examine and passes the index's field list on every search. Do
  not go back to `ManagedQuery(term)` alone.
- Dashboard calls to the kit's API need
  `security: [{ scheme: 'bearer', type: 'http' }]` (`cafe-api.js`). The
  acceptance tests' Management API calls go through `backofficeApi(page)` in
  `acceptance/tests/helpers.js`.
- Staff provisioning runs on `IBackgroundTaskQueue`, member area
  provisioning repairs the public access cache, and the café tables are
  created outside any transaction (no migration plan on this branch). All
  three guard against first boot faults written up in `umbraco-bugs/`. Leave
  them in. On 17 a SQLite wait never times out, so a first boot write that
  holds one lock while waiting for another can stop the site for good.
- `tools/convert-usync-19-to-17.py` made the first `uSync/v17/` from
  `uSync/v19/`. It is the record of the mapping, not a routine: the folder is
  now uSync 17's own export and is edited through the backoffice.
- A site that stops answering on first boot: get the threads with
  `dotnet-stack report -p <pid>` before stopping it.

## Releases

Both workflows run on the owner's Mac (`runs-on: [self-hosted, macOS]`), a
self-hosted runner registered for this repository in `~/actions-runner-clean-bean`.
A job uses the same ports as the local tools and stops whatever is listening
on them, so do not start a workflow run while a local test is going.

`.github/workflows/pr-build.yml` builds the packages and runs both install
tests on every pull request. `.github/workflows/release-nuget.yml` publishes to
nuget.org when a GitHub Release is published; the tag is the version. Only the
owner creates releases, tags and nuget.org policies.

## Log Umbraco bugs in `umbraco-bugs/`

When work here turns up a bug in Umbraco CMS or one of its packages, write it
up in `umbraco-bugs/` (one markdown file per bug, plus a row in
`umbraco-bugs/README.md`). Do not file it: Paul does that.
