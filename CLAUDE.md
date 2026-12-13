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

Scripts are bash and live in `tools/`. They need the .NET 11 SDK on `PATH`
(`global.json` pins it), `curl`, `lsof` and `unzip`. Ports: dev site 39191 and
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
- The install tests need `dotnet new install Umbraco.Templates::19.0.0` once,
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
  `uSync/v19/`. Commit it, regenerate the models, and rebuild the packages so
  `package.zip` carries it.
- A change to what the package import does is a new step at the end of
  `StarterKitPackageMigrationPlan`. Never edit a step that has shipped.
- `tools/port-from-tutorial.sh` was the one-off port and must not be run
  again: it would overwrite everything done since. `tools/PORT-SOURCE.md`
  records the source commit.

## Releases

Both workflows run on the owner's Mac (`runs-on: [self-hosted, macOS]`), a
self-hosted runner registered for this repository in `~/actions-runner-clean-bean`.
A job uses the same ports as the local tools and stops whatever is listening
on them, so do not start a workflow run while a local test is going.

Before a release, work through `docs/releasing.md`.

`.github/workflows/pr-build.yml` builds the packages and runs both install
tests on every pull request. `.github/workflows/release-nuget.yml` publishes to
nuget.org when a GitHub Release is published; the tag is the version. Only the
owner creates releases, tags and nuget.org policies.

## Documents

`docs/` is the user documentation (`docs/README.md` is the index).
`docs/nuget/<PackageId>.md` is each package's nuget.org readme, packed as
`README.md`: use absolute links there, since nuget.org cannot follow relative
ones. `umbraco-marketplace.json` and `umbraco-marketplace-readme.md` are read
by the Umbraco Marketplace from `main`. `docs/releasing.md` has the release
and Marketplace checklist.

When a change adds or alters a setting, an endpoint, a page, a block or an
install step, update the page that covers it in the same pull request.
Screenshots in `docs/images/` are taken from a cold booted dev site at 1440 by
900 (1536 by 900 for the backoffice). Replace one only when the design it
shows has changed.

## Log Umbraco bugs in `umbraco-bugs/`

When work here turns up a bug in Umbraco CMS or one of its packages, write it
up in `umbraco-bugs/` (one markdown file per bug, plus a row in
`umbraco-bugs/README.md`). Do not file it: Paul does that.
