# Upgrading and versions

## How the version numbers work

- **The major version matches Umbraco's major.** Clean Bean 19.x is for
  Umbraco 19, Clean Bean 17.x is for Umbraco 17.
- **Minor and patch belong to Clean Bean.** `19.1.0` is a Clean Bean feature
  release, not a sign that it needs Umbraco 19.1. The table below says which
  Umbraco version each release was built and tested on.
- **Every package in a release has the same version.** Always use one version
  across `CleanBean`, `CleanBean.Core`, `CleanBean.Membership`,
  `CleanBean.Backoffice`, `CleanBean.Headless` and the template.
- Pre-releases are `-beta01`, `-rc01` and so on. Add `--prerelease` to
  `dotnet add package` or `dotnet new install` to get one.

There is no Clean Bean 18. Umbraco 18 is a short term release, so the kit
goes from 19 back to the long term 17.

| Clean Bean | Umbraco | .NET | uSync | Branch |
|---|---|---|---|---|
| 19.0.0-beta01 (not yet released) | 19.0.0 | 11 | 19.0.0 | `main` |
| 17.0.0-beta01 (not yet released) | 17.8.3 | 10 | 17.6.5 | `dev/v17` |

The [changelog](../CHANGELOG.md) lists what changed in each release.

## Updating a package install

If you swapped to the code packages (as [Customising](customising.md#keeping-your-changes)
suggests), update them together:

```bash
dotnet add package CleanBean.Core --version 19.0.1
dotnet add package CleanBean.Membership --version 19.0.1
dotnet add package CleanBean.Backoffice --version 19.0.1
dotnet add package CleanBean.Headless --version 19.0.1
```

Code changes arrive straight away. Your views and assets are not touched, so
if a release changes a view you want, copy it from the release on GitHub.

If you still have the `CleanBean` package, updating it brings the new views
and assets too, **and overwrites any you have edited** on the next build.

### What happens to content and the database

- The content import is an Umbraco **package migration** that runs once. A
  later release never imports the content again, so your pages are safe.
- If a release needs to change the schema (a new property, a new table), it
  adds a new step to the end of the migration plan. Only the new steps run,
  once, on the next start. The changelog says when a release does this.
- The café's own tables have their own migration plan (`CafeTables`), which
  works the same way.

Back up the database before any upgrade.

## Updating a template install

A template install is your own code, so there is nothing to update
automatically. To take a fix from a later release, read the changelog and
the release's pull requests on GitHub, and copy the change across.
`dotnet new install Umbraco.Community.Templates.CleanBean` only changes what
new solutions start from.

## Updating Umbraco

Within a major (19.0 to 19.1, say), update Umbraco as you normally would.
Clean Bean 19 packages depend on Umbraco 19 and work with any 19.x.

For a new Umbraco major, wait for the Clean Bean release with that major, then
update Umbraco and Clean Bean together.

## Moving from Umbraco 17 to 19

Clean Bean 17 and 19 model the menu differently: 19 keeps menu items in the
Library, which Umbraco 17 does not have. Moving a live 17 site to 19 is an
Umbraco upgrade first, then a content change. There is no automatic step for
it yet. The `dev/v17` branch's documents describe the 17 menu model.

## Removing Clean Bean

There is no uninstaller. Work in this order, because while the packages are
installed the kit recreates its tables and groups on every start:

1. In the backoffice, delete the content, then the Library items, document
   types, data types and dictionary items. Move any orders or messages you want
   to keep out of the database first.
2. Remove the packages: `dotnet remove package CleanBean`, and any of
   `CleanBean.Core`, `CleanBean.Membership`, `CleanBean.Backoffice` and
   `CleanBean.Headless` you added.
3. Delete the views and the `wwwroot/clean-bean/` folder the package copied
   into your site.
4. Start the site, then delete the "Café staff" user group, the "Customers"
   member group and the six `usual...` properties on the Member type.
5. Optionally drop the tables `cleanBeanContactSubmission`, `cleanBeanOrder`
   and `cleanBeanMessage`.
