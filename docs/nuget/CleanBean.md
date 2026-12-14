# Clean Bean starter kit for Umbraco

![The Clean Bean home page](https://raw.githubusercontent.com/prjseal/Clean-Bean/main/docs/images/home.jpg)

Clean Bean is a starter kit for Umbraco: the website of a small coffee shop,
ready to run and ready to change. Install it into a new Umbraco site and the
first start brings in the pages, the menu, the photos and a working member
area.

## What you get

- **Pages built from 23 Block Grid blocks**: heroes, feature grids, stats,
  timeline, FAQ, gallery, menu cards, a visit panel with map and opening hours,
  and more.
- **A menu of reusable items**: each food and drink is a Menu Item node with
  a price, calories and a dietary tag, picked into categories.
- **Site search** over pages and menu items, on Examine.
- **A contact form** that stores every message and emails it to you.
- **A member area**: register, log in, reset a password, save a usual order,
  order it for pickup and message the café.
- **A Café section in the backoffice** where staff move orders from Received
  to Ready to Collected and reply to messages.
- **A headless API** for the menu, search, dictionary and contact form, with
  Next.js revalidation.
- **Security set up for you**: security headers, rate limited forms, a branded
  404 and error page, and authenticator app two-factor login for the
  backoffice.

## Install

This version is for Umbraco 17. On a new, empty Umbraco 17 site (.NET 10):

```bash
dotnet new install Umbraco.Templates::17.9.0
dotnet new umbraco -n MyCafe --development-database-type SQLite
cd MyCafe
dotnet add package CleanBean --version "17.*-*"
dotnet run
```

The version range keeps you on the releases for Umbraco 17 (use `"17.*"` once
17.0.0 is out). The first start imports the document types, pages, menu and
photos and publishes them. It runs once.

**Before you edit any views**, swap this package for the code packages
(`CleanBean.Core`, `CleanBean.Membership`, `CleanBean.Backoffice`,
`CleanBean.Headless`). This package copies its views into your site on every
build, so edits would be overwritten.
[Keeping your changes](https://github.com/prjseal/Clean-Bean/blob/dev/v17/docs/customising.md#keeping-your-changes)

Prefer a whole solution with the code in your own projects? Use the template:
`dotnet new install "Umbraco.Community.Templates.CleanBean::17.*-*"`.

## After installing

- No users or members ship with the kit. Register a member at `/register/`.
- Put staff in the **Café staff** user group to give them the Café section.
- Set up SMTP and `Cafe:ContactForm:To` so contact messages and password
  resets are emailed.

## Versions

The major version matches Umbraco's major. Minor and patch belong to Clean
Bean. All packages in a release share one version.

| Clean Bean | Umbraco | .NET |
|---|---|---|
| 19.x | 19 | 11 |
| 17.x | 17 (17.9.0 or later) | 10 (runtime 10.0.16 or later) |

## Documentation

- [Getting started](https://github.com/prjseal/Clean-Bean/blob/dev/v17/docs/getting-started.md)
- [Configuration](https://github.com/prjseal/Clean-Bean/blob/dev/v17/docs/configuration.md)
- [All the documentation](https://github.com/prjseal/Clean-Bean/blob/dev/v17/docs/README.md)
- [Changelog](https://github.com/prjseal/Clean-Bean/blob/dev/v17/CHANGELOG.md)
- [Report an issue](https://github.com/prjseal/Clean-Bean/issues)

MIT licence.
