# Clean Bean starter kit plan

**Status: plan agreed (2026-12-13). Nothing is built. The owner answered all seven decisions in §9 the same day.**

Turn the Clean Bean site in `src/` into a starter kit that anyone can install,
in its own repository, `prjseal/Clean-Bean`, laid out like the owner's other
starter kit, `prjseal/Clean`.

> This plan was written in the tutorial repository, `prjseal/umbraco-18-tutorial`,
> where the site was built. "This repo", "here", `src/`, `00-html-css-js/`,
> `tutorial/` and `docs/as-built/` all mean that repository. "The new repo"
> and `Clean-Bean` mean this one.

## 1. What was read to write this

| Source | State on 2026-12-13 |
|---|---|
| `prjseal/Clean-Bean` | Private, `main` holds only `LICENSE` (MIT) and a one-line `README.md` |
| `prjseal/Clean`, branch `dev/v19` | Clean 19.0.0-rc04, Umbraco 19, net11.0. This is the layout to copy. `main` and `dev/v8` are Umbraco 18.3.1 on net10.0, `dev/v7` is Umbraco 17.5.1 on net10.0 |
| This repo, `src/CleanBean.Site` | One project, Umbraco 19.0.0, net11.0, uSync 19.0.0, 298 uSync files, 87 views, 74 generated models |
| nuget.org | `CleanBean`, `CleanBean.Core`, `CleanBean.Headless`, `CleanBean.Membership`, `CleanBean.Backoffice` and `Umbraco.Community.Templates.CleanBean` are all unclaimed |

## 2. What "structured like Clean" means

Clean's `dev/v19` branch has five projects under `template/`, plus a template
pack at the repo root:

| Clean project | Job | Published as |
|---|---|---|
| `Clean` | The installable package. Holds views and `wwwroot` (copied into the host site by `build/Clean.targets`) and an embedded `package.zip` that a `PackageMigrationPlan` imports (schema, content, media) | NuGet `Clean` |
| `Clean.Blog` | The real Umbraco site used for development. uSync is its source of truth. A `PackageController` exports `package.zip` from it | Not packed, but it is the site the template creates |
| `Clean.Core` | Code with no dependency on generated models: controllers, view components, services, helpers | NuGet `Clean.Core` |
| `Clean.Headless` | API controllers and Next.js revalidation | NuGet `Clean.Headless` |
| `Clean.Models` | Committed Models Builder output (`SourceCodeManual`) | Not packed, part of the template |
| `template-pack.csproj` | Packs `template/` as a `dotnet new` template | NuGet `Umbraco.Community.Templates.Clean` |

Two ways to install follow from that, and Clean Bean should offer both:

1. **Package**: `dotnet add package CleanBean` into a fresh `dotnet new umbraco` site.
2. **Template**: `dotnet new umbraco-starter-cleanbean -n MySite`, which gives a full solution.

Around the code, Clean has PowerShell scripts and workflows that build the
packages, install them into a fresh site, drive it with Playwright and publish
to nuget.org by trusted publishing when a GitHub Release is created.

## 3. Proposed projects

Seven projects: Clean's five, mirrored one for one, plus two for the parts
Clean does not have.

| Project | Mirrors | Holds (from `src/CleanBean.Site` unless said) |
|---|---|---|
| `CleanBean` | `Clean` | Views, `wwwroot` assets, `build/CleanBean.targets`, `Migrations/` (package import plan, embedded `package.zip`), the manifest reader |
| `CleanBean.Site` | `Clean.Blog` | The dev site and template output: `Program.cs`, `appsettings*.json`, `uSync/v19/`, views, `PackageController`, `ApiClientSetup` |
| `CleanBean.Core` | `Clean.Core` | Contact form, site search, `PublishedContentExtensions`, `CafeTime`, constants, security headers and rate limiting as pipeline filters, the custom tables (`Persistence/`, `CafeData`) |
| `CleanBean.Headless` | `Clean.Headless` | New code, in 19.0.0 (owner, D2). A small API (menu, search, dictionary, contact) and Next.js revalidation, ported from Clean.Headless |
| `CleanBean.Models` | `Clean.Models` | The 74 committed `*.generated.cs` files, moved out of `umbraco/models/` |
| `CleanBean.Membership` | new | Register, login, forgot and reset password, usual order, place order and messages surface controllers, their form models, `MembershipProvisioningComposer` |
| `CleanBean.Backoffice` | new | The Café section: `App_Plugins/CleanBeanCafe`, `CafeInboxController`, `CafeInboxApiComposer`, `CafeStaffProvisioningComposer`, and the 2FA provider (`App_Plugins/TwoFactorProviders`, `UmbracoUserAppAuthenticator`, `GoogleAuthenticator`) |

Dependencies:

```
CleanBean (package)
├── CleanBean.Core
├── CleanBean.Membership ── CleanBean.Core
├── CleanBean.Backoffice ── CleanBean.Core
└── CleanBean.Headless ──── CleanBean.Core

CleanBean.Site ── Core, Membership, Backoffice, Headless, Models
```

Published packages: `CleanBean`, `CleanBean.Core`, `CleanBean.Membership`,
`CleanBean.Backoffice`, `CleanBean.Headless` and
`Umbraco.Community.Templates.CleanBean` (short name
`umbraco-starter-cleanbean`). As with Clean, the README tells people to swap
`CleanBean` for the code packages once the site is running, so later updates
do not overwrite their views.

Orders and messages are written by members and read by staff, so their tables
and `CafeData` sit in Core, where both Membership and Backoffice can reach
them.

## 4. What has to change in the code

Moving files is most of the work. These are the parts that need real changes,
because a package cannot ship `Program.cs`, `appsettings.json` or generated
models.

1. **No generated models outside the site and views.** `SiteSearchService`
   and `PublishedContentExtensions` use `PublishedModels` types today. In a
   package install the models are generated inside the host site, so Core,
   Membership, Backoffice and Headless must read by alias or through small
   interfaces. Only views and `CleanBean.Site` may use the models.
2. **`Program.cs` moves into composers.** The branded 500 page, HSTS, security
   headers and the rate limiter become an `UmbracoPipelineFilter` and service
   registrations in `CleanBean.Core`, so a package install gets them with no
   edits to the host's `Program.cs`. The rate limiter must still run after
   routing.
3. **Settings a package cannot set.** `Error404Collection` becomes a last
   chance content finder (Clean's `ErrorPageLastChanceFinder` pattern).
   `Indexing:IndexExternalBlockElements`, member lockout and password rules
   are applied in code where that is safe, and listed in the README otherwise.
4. **Things the package XML does not carry.** Member types, member groups,
   public access rules and user groups are not in a `package.zip`. The two
   provisioning composers already create the groups and access rules on boot.
   The Member type's `usual*` properties come from uSync today, so the package
   path needs a migration step that adds them.
5. **Backoffice files as static web assets.** `CleanBean.Backoffice` becomes a
   Razor class library so `/App_Plugins/CleanBeanCafe/*` is served from the
   package with no file copying. The plugin is plain JavaScript with no build
   step, which keeps this simple.
6. **Front-end assets.** `style.css`, the scripts and fonts are generated in
   this repo from `00-html-css-js/`. Their source is copied into the new repo
   with the esbuild step, and the new repo owns it from then on (owner, D3).
   The built files are committed in the new repo so packing needs no Node.
   They move under one folder (`wwwroot/clean-bean/`) so they cannot collide
   with a host site's own `style.css` or `script.js`.
7. **Leave the production-only code behind.** `StaleBinaryCleanup`,
   `SingleServerComposer`, `StartupDatabase`, `appsettings.Production.json`,
   the UmbHost deploy workflow, the Cloudflare assumption in `ClientIp` (make
   it a setting, off by default), and every real address and credential
   (`cleanbeancafeuk@gmail.com`, the admin and staff logins, the
   `Global:Id`). The kit creates the "Café staff" user group but no demo user.
   No demo members, orders or messages ship (owner, D5).
8. **Template renaming.** `dotnet new` replaces `CleanBean` with the user's
   project name everywhere except the uSync folder (copied as is). Strings
   that must match across both, such as the section alias
   `CleanBean.Section.Cafe`, the config root `CleanBean:` and
   `MigrationPlan("CleanBean")`, need checking in a template install with a
   different name. Where they could drift, rename them so the replacement does
   not touch them (for example `Cafe.Section`).

## 5. Versioning and branches

- **Major matches Umbraco's major.** Minor and patch belong to Clean Bean and
  move with its own releases: `19.0.0`, `19.0.1`, `19.1.0`. `19.1.0` says
  nothing about Umbraco 19.1. The README carries a table of which Umbraco
  version each release was built and tested on.
- All packages in a release share one version number, as in Clean.
- Pre-releases follow Clean: `19.0.0-beta01`, `19.0.0-rc01`. CI builds are
  `X.Y.Z-ci.bNNNNNNN` on GitHub Packages.
- Branches: `main` is the current major (19). Umbraco 17 lives on `dev/v17`,
  with its own target framework, `uSync/v17/` folder and release line. Tags
  are `v19.0.0` and `v17.0.0`. There is no Clean Bean 18 (owner, D4).
- A release is a GitHub Release on a tag. The release workflow packs and
  pushes to nuget.org by trusted publishing (one policy on nuget.org for the
  new repo, plus the `NUGET_USER` secret).

## 6. Umbraco 17

The owner chose 19 and then 17 only (D4). Umbraco 18 is skipped: it is STS
and its support ends first, and 17 is the LTS.

17 gets its own branch, not a multi-targeted code base. The framework
(net11.0 against net10.0), the uSync folder and the `package.zip` all differ
by major, and this is how Clean does it.

What Clean Bean 19 uses that 17 lacks. Each line was proven on a real 17
install (this copy of the table, on the `dev/v17` branch, is the current one).

| Feature in the 19 kit | Umbraco 17 | Proven on 17.5.1 |
|---|---|---|
| net11.0 | net10.0 | Yes. Retargeted, and everything but the search service compiled at once |
| Split single editors (`UrlPicker.Single`, `DropDown.Single`, `MediaPicker.Single`, typed `Label.*`) | Map back to `MultiUrlPicker`, `DropDown.Flexible`, `MediaPicker3` and `Label` | Yes: none of the split aliases is in Umbraco.Core 17.5.1. The stored values need no change: 19 already keeps links, media and dropdown values as the arrays 17 uses. Only the editor alias and its config are mapped. One catch: on 19 `MediaPicker3` always picks several, on 17 it picks one unless its config says `multiple`, so the three multi pickers get that setting |
| Umbraco Search (`ISearcher`, `ISearcherResolver`) in `SiteSearchService` | An Examine implementation behind `ISiteSearchService` | Yes: not in 17.5.1, and the Umbraco Search packages on nuget.org have stable releases for 19 only. `IndexExternalBlockElements` is not in 17 either. The Examine version passes the acceptance suite's search test. It has to pass the index's field list on every search (see `umbraco-bugs/`) |
| Library elements (67 menu items and one reusable block) and `Umbraco.ElementPicker` | No Library. Menu items: see "The menu on 17" below. The reusable "Come say hello" block is copied into the two pages that used it | Yes: `IElementService`, `ElementPublishedNotification` and `Umbraco.ElementPicker` are not in 17.5.1. The content node model runs and passes the suite |
| `IEmailSender.IsEmailConfigured()` | `CanSendRequiredEmail()` | Yes: 17.5.1 has only `CanSendRequiredEmail` |
| Backoffice extensions (section, dashboards, 2FA) | Work, with one change | Yes, on the running site. The manifests and elements are unchanged. The dashboards' calls to the kit's API must ask the 17 HTTP client for the bearer token (`security: [{ scheme: 'bearer', type: 'http' }]`), or they get a 401 |
| OpenAPI documents for the kit's two APIs (`Microsoft.AspNetCore.OpenApi` on 19) | Swashbuckle, which is what 17 uses | Yes: `HeadlessApi` and `CafeInboxApiComposer` are written against `SwaggerGenOptions` on the 17 branch |
| The root page's name is left out of addresses (19's default) | `HideTopLevelNodeFromPath` defaults to false on 17, so every address would start `/home/` | Yes. `CoreComposer` sets it to true unless the host has set it. It is set in code, so a package install gets it too |
| uSync 19, `uSync/v19/` | uSync 17.3.5, `uSync/v17/`, produced by importing the mapped files into a 17 site and exporting again | Yes. `tools/convert-usync-19-to-17.py` did the mapping and is kept as the record. The folder is uSync 17's own export, and it imports into a new site with no errors and no changes on a second export. It does not delete en-US, because doing so on a first boot breaks routing on 17 (see `umbraco-bugs/`) |
| First boot on SQLite | The same code, with three more guards | Yes. On 17, public access rules made on a first boot could be missing from the cache, and a write on first boot (the staff user group, the café tables' migration plan) could deadlock with a reader and stop the site for good. The rules cache is repaired, the user group is made on Umbraco's background queue, and the café tables are made outside any transaction, not by a migration plan. All written up in `umbraco-bugs/` |
| The acceptance suite | One change to the helpers | Yes. The 17 backoffice keeps its token in a cookie and expects a placeholder bearer header, so the tests' Management API calls send one |

### The menu on 17 (confirmed by the owner, 2026-12-13)

On 19 each food or drink is a Menu Item element in the Library. A Menu
Category block on the Menu page picks items with the Element Picker, and a
member's usual order stores the key of the drink they picked.

**Menu items are content nodes, picked with a content picker.**

- A new document type, **Menu Items** (`menuItems`), is a folder. One node of
  it sits under Home, beside Site Settings. It has no template.
- **Menu Item** (`menuItem`) stops being an element type and becomes a
  document type with no template, allowed only under Menu Items. Its
  properties do not change: price, kilocalories, kilocalorie note, dietary
  tag. The node name is still the item's name.
- The 67 items keep their keys, so nothing that refers to one changes.
- The Menu Category block's `items` property changes editor from Element
  Picker to **Multi-Node Tree Picker**, limited to Menu Item nodes under the
  Menu Items folder. The stored value stays a list of the same keys.
- The usual order still stores the drink's key. Nothing changes for a member.
- Menu item nodes have no template, so they have no page of their own: a
  request for one gets the 404 page. They are left out of the navigation, the
  sitemap and the page results of the search.
- Search gets simpler than on 19: published menu items are in Examine's
  external index, so the search asks that index for `menuItem` nodes, and
  keeps the ones picked on the Menu page, as now.

Why this and not blocks inside each category: an item stays a thing of its
own, edited in one place and picked wherever it is wanted, with one price
everywhere. That is what the Library gives on 19, so the two majors work the
same way for an editor and the code differs least. With blocks, an item that
appears in two categories would be two copies, and the usual order would point
at a block inside a page.

What it costs: 67 nodes in the content tree under one folder, and menu items
are "pages" as far as Umbraco is concerned, so each place that lists pages has
to leave them out.

Clean's `dev/v7` branch (Umbraco 17.5.1) is the reference for package
versions and for how Clean handled the same differences.

Outcome: 19 is built and tested. 17 is built and tested on the `dev/v17`
branch, with its menu modelled differently from the series. The last column of
the table says what was proven on a real 17.5.1 install.

**Target version (owner, 2026-12-13): Umbraco 17.8.3**, with uSync 17.6.5.
The table above was worked out on 17.5.1, the version Clean's `dev/v7` uses.
The branch was then moved to 17.8.3 and every check was run again there: the
dev site, repeated package installs, repeated template installs and the
acceptance suite. The workarounds for the 17 faults in `umbraco-bugs/` were
left in. Whether 17.8.3 still has those faults without the workarounds was not
tested.

Added at the owner's request the same day, on this branch: a Next.js site
(`nextjs/`) that proves the headless API, and video and screenshot evidence
from the acceptance suite, uploaded by the GitHub workflows.

## 7. Phases

Each phase ends with something that can be checked. Nothing is published
until phase 5.

**Phase 0. Decisions.** Done (2026-12-13, §9). The package IDs are claimed
on nuget.org by the first pre-release, not by placeholders.

**Phase 1. Repository skeleton.** In `Clean-Bean`, on a branch: `template/`
with the seven empty projects, `CleanBean.sln` (all projects) and
`CleanBean.Template.sln` (without the package project), `template-pack.csproj`,
`.template.config/template.json`, `.gitignore`, `README.md`, `CHANGELOG.md`,
`CLAUDE.md`, `umbraco-bugs/`. Check: `dotnet build` passes.

**Phase 2. Port the site (template path).** Copy `src/CleanBean.Site` in by a
script that records the source commit, split it across the projects as in §3,
and make the changes in §4 items 1 to 3 and 5 to 7. Models Builder switches to
`SourceCodeManual` writing to `CleanBean.Models`. Check: a cold boot from
`uSync/v19/` renders every page, and the acceptance suite
(`tutorial/acceptance/`, 40 Playwright tests, copied into the new repo) passes.

**Phase 3. Package path.** Add `PackageController` and the export script,
the `PackageMigrationPlan`, the Member type migration (§4 item 4) and
`CleanBean.targets`. Check: in a fresh `dotnet new umbraco` site,
`dotnet add package CleanBean` from a local feed gives the same pages, the
member journey and the Café section, with no manual steps beyond those in
the README. Run the install several times in a row, since Clean found boot
failures that only show on some runs.

**Phase 4. Template path.** `template.json` with the exclusions, generated
ports and GUIDs, then install the template under a different name. Check:
the acceptance suite passes on the renamed solution (§4 item 8).

**Phase 5. Automation, documents and first release.** Port from Clean only
the workflows needed at first: PR build with package and template install
tests, and release to nuget.org. Later, as wanted: nightly test against the
latest Umbraco, package update PRs, the ZAP scan. Write the README (both
install methods, version table, the switch to the code packages), a feature
guide and the Marketplace files. Release `19.0.0-beta01`, test it from
nuget.org, then `19.0.0`. The owner makes the repository public and sets up
trusted publishing.

**Phase 6. Umbraco 17** on `dev/v17`, following §6: prove each line of the
table on a 17 install, remodel the menu, then run phases 3 to 5 again for 17.
Release `17.0.0`.

**Phase 7. Records here.** Add the starter kit to this repo's README and
`docs/as-built/`, and decide whether the series' companion pages should link
to it.

## 8. Risks

- **Package size.** The 13 demo photos are about 14 MB and go inside
  `package.zip`. Acceptable, but resize them if nuget.org or install time
  complains.
- **First boot on SQLite.** This repo's records and Clean's both describe
  lock races on a fresh install. The repeated install test in phase 3 is
  there to catch them.
- **Two copies of the site.** After the port, `src/` here and the new repo
  would drift, so `Clean-Bean` is the source after the port and `src/` here
  takes no new features (owner, D3).
- **Scope of Clean's automation.** Clean has 36 PowerShell scripts and 8
  workflows. Porting all of them before a first release would take longer
  than the kit itself, so phase 5 takes only what a release needs.
- **17 is unproven.** Nothing in §6 has been run.

## 9. Owner decisions (answered 2026-12-13)

| # | Question | Decision |
|---|---|---|
| D1 | Package and template names | `CleanBean`, `CleanBean.Core`, `CleanBean.Membership`, `CleanBean.Backoffice`, `CleanBean.Headless`, `Umbraco.Community.Templates.CleanBean`, short name `umbraco-starter-cleanbean` |
| D2 | Clean Bean has no headless API. Build `CleanBean.Headless` as new work? | Yes, small, in 19.0.0 |
| D3 | After the port, which repo owns the site and its CSS and JS source? | `Clean-Bean`. It gets a copy of the CSS and JS source with the esbuild step. `src/` here stays as the record of the series and takes no new features |
| D4 | Which older majors after 19? | 17 only. 18 is skipped |
| D5 | Demo data beyond content | None. Pages, media and the menu only. The "Café staff" user group is created, with no users or members. The README shows how to register a member and add a staff user |
| D6 | How many projects | Seven, as in §3 |
| D7 | Name of the dev site project | `CleanBean.Site` |
