# Clean Bean documentation

Clean Bean is a starter kit for Umbraco: the website of a small coffee shop,
with a menu, a member area where customers order and message the café, and a
section in the backoffice where staff deal with both. These pages explain how
to install it, set it up, change it and keep it up to date.

![The Clean Bean home page](images/home.jpg)

## Using the kit

| Page | Read it to |
|---|---|
| [Getting started](getting-started.md) | Install the kit, start it for the first time and take your first steps |
| [Configuration](configuration.md) | Look up every setting, its default and what happens without it |
| [Feature guide](features.md) | See what the kit does and which project each part lives in |
| [Content model](content-model.md) | Find your way around the document types, blocks, Library and dictionary |
| [Members and the Café section](members-and-cafe.md) | Understand the member area, orders, messages, staff and two-factor login |
| [Headless API](headless-api.md) | Call the menu, search, dictionary and contact endpoints, and wire up Next.js |
| [Customising](customising.md) | Keep your own changes, edit views, CSS and JavaScript, add blocks, leave parts out |
| [Upgrading and versions](upgrading.md) | Understand the version numbers, update the packages and remove the kit |
| [Troubleshooting](troubleshooting.md) | Fix the problems people meet most often |

## Working on the kit itself

| Page | Read it to |
|---|---|
| [Releasing](releasing.md) | Publish a release to nuget.org and check the Umbraco Marketplace listing |
| [CLAUDE.md](../CLAUDE.md) | Build the packages, run the install tests and the other routines |
| [Acceptance suite](../acceptance/README.md) | Run the Playwright tests against a site |
| [Next.js demo](../nextjs/README.md) | Run the headless demo site |
| [Umbraco bugs](../umbraco-bugs/README.md) | See the bugs in Umbraco found while building the kit, and the workarounds |

## At a glance

| | |
|---|---|
| Umbraco | 19.0.0 on `main`. Umbraco 17 lives on the `dev/v17` branch |
| .NET | 11 (Umbraco 19), 10 (Umbraco 17) |
| Database | Built and tested on SQLite |
| Packages | `CleanBean`, `CleanBean.Core`, `CleanBean.Membership`, `CleanBean.Backoffice`, `CleanBean.Headless` |
| Template | `Umbraco.Community.Templates.CleanBean`, short name `umbraco-starter-cleanbean` |
| Licence | MIT |
| Source | <https://github.com/prjseal/Clean-Bean> |
| Issues | <https://github.com/prjseal/Clean-Bean/issues> |
