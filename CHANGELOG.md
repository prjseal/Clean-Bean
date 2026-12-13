# Changelog

All packages in a release share one version number. The major version matches
the Umbraco major. Minor and patch versions belong to Clean Bean, so `19.1.0`
says nothing about Umbraco 19.1: the table in the README lists the Umbraco
version each release was built and tested on.

## 19.0.0-beta01 (not released)

First version of the starter kit, ported from the site built in the Clean Bean
tutorial series for Umbraco 19 (source commit in `tools/PORT-SOURCE.md`).

- Six packages: `CleanBean`, `CleanBean.Core`, `CleanBean.Membership`,
  `CleanBean.Backoffice`, `CleanBean.Headless` and the template
  `Umbraco.Community.Templates.CleanBean` (short name
  `umbraco-starter-cleanbean`).
- Built and tested on Umbraco 19.0.0, .NET 11 and uSync 19.0.0.
- New since the tutorial site: the headless API (menu, search, dictionary
  items, contact form) and the Next.js revalidation hooks.
- Everything a package install needs is registered by composers. Nothing
  depends on `Program.cs` or `appsettings.json`.
- The password reset link uses `UmbracoApplicationUrl` when it is set, and a
  failed send no longer shows an error to the visitor.
- No users, members, orders or messages ship. The install creates the "Café
  staff" user group and the "Customers" member group.
