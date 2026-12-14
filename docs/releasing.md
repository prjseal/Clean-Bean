# Releasing

How a Clean Bean release for Umbraco 17 reaches nuget.org and the Umbraco
Marketplace, and what to check on both. Only the owner creates releases, tags
and nuget.org policies.

Releases for Umbraco 17 are made from the `dev/v17` branch, with the same
package IDs as the Umbraco 19 releases on `main` and versions `17.x.y`.

## What gets published

| Package | Readme on nuget.org | Listed on the Marketplace |
|---|---|---|
| `CleanBean` | `docs/nuget/CleanBean.md` | Yes: the only package tagged `umbraco-marketplace` |
| `CleanBean.Core` | `docs/nuget/CleanBean.Core.md` | No |
| `CleanBean.Membership` | `docs/nuget/CleanBean.Membership.md` | No |
| `CleanBean.Backoffice` | `docs/nuget/CleanBean.Backoffice.md` | No |
| `CleanBean.Headless` | `docs/nuget/CleanBean.Headless.md` | No |
| `Umbraco.Community.Templates.CleanBean` | `docs/nuget/Umbraco.Community.Templates.CleanBean.md` | No (a template has no Umbraco dependency) |

Each package packs its own readme as `README.md`, so the nuget.org page
describes that package. The readmes use absolute links and image addresses,
because nuget.org cannot follow links relative to the repository.

## One-off set-up (before the first release)

This is done once for the repository, whichever branch releases first. The
workflow file has the same name on both branches, so one trusted publishing
policy covers both.

- [ ] Make the repository public. nuget.org and the Marketplace read images,
      `umbraco-marketplace.json` and the Marketplace readme from it, and
      cannot see a private repository.
- [ ] On nuget.org, add a **trusted publishing policy** for
      `prjseal/Clean-Bean` and the workflow file `release-nuget.yml`.
- [ ] Add the repository secret `NUGET_USER`: the nuget.org profile that owns
      the policy.
- [ ] Register the self-hosted runner (see `CLAUDE.md`, Releases).

## Each release

1. **Pick the version.** The major matches Umbraco's major. Minor and patch
   numbers belong to Clean Bean, and every package in a release shares one
   version.
2. **Update the files that carry it**, on a branch:
   - `<Version>` in the five library `.csproj` files and `<PackageVersion>`
     in `template-pack.csproj` (the release workflow overrides them from the
     tag, but keep them in step for local builds),
   - the version table in `README.md` and
     `docs/nuget/CleanBean.md`,
   - `CHANGELOG.md`: move "not released" to the date.
3. **Check the documents still match the code**: any new setting in
   `docs/configuration.md`, any new endpoint in `docs/headless-api.md`, new
   screenshots in `docs/images/` if the design changed.
4. **Merge** to `dev/v17` once the PR build is green.
5. **Create a GitHub Release** on a new tag, with `dev/v17` as its target:
   `v17.0.0`, or `v17.0.0-beta01` for a pre-release (tick "Set as a
   pre-release"). The release notes are the changelog entry.
6. `release-nuget.yml` builds the packages at the tag's version, runs both
   install tests and the Next.js test, publishes to nuget.org and attaches the
   `.nupkg` files to the release. If a test fails nothing is published.
7. **Check nuget.org** once the packages are indexed (up to an hour): each
   page shows its readme, icon, licence, repository link and the Umbraco
   dependency.
8. **Install from nuget.org** into a new site, both ways, as in
   [Getting started](getting-started.md).

## The Umbraco Marketplace

The Marketplace finds packages on nuget.org by themselves. Nothing is
submitted.

### What makes `CleanBean` appear

| Requirement | Where it is met |
|---|---|
| The NuGet tag `umbraco-marketplace` | `PackageTags` in `template/CleanBean/CleanBean.csproj` |
| A dependency on an `Umbraco.Cms.*` package | `Umbraco.Cms.Web.Website`, as a range `[17.9.0, 18.0.0)` so the Marketplace shows "Umbraco 17" for these versions |
| An icon | `PackageIcon`, `template/images/logo.png` (512 by 512 PNG) |
| A project address | `PackageProjectUrl`, `https://github.com/prjseal/Clean-Bean`. The Marketplace looks for `umbraco-marketplace.json` at the root of the default branch there, which is `main` |

Only `CleanBean` carries the tag. The code packages and the template are
parts of the kit, not separate products, and the Marketplace guidance is to
tag only the package people install.

### The files it reads

| File | Holds |
|---|---|
| `umbraco-marketplace.json` | Title, description, category, tags, author, documentation and issue links, screenshots, related packages. Schema: <https://marketplace.umbraco.com/umbraco-marketplace-schema.json> |
| `umbraco-marketplace-readme.md` | The long description on the listing. When this file exists it is shown in place of the NuGet readme |

Both are read from `main` only. The copies on `dev/v17` are not read, so the
listing text for Umbraco 17 lives on `main`, in the same two files as the
text for 19: edit them there. A change to them reaches the listing without a
new release. The screenshots are served from `docs/images/` on `main`.

### Refresh and check

- The Marketplace looks for new packages once a day (04:00 UTC) and refreshes
  known ones every two hours.
- To refresh `CleanBean` straight away (once a minute at most):

  ```bash
  curl -X POST https://functions.marketplace.umbraco.com/api/InitiateSinglePackageSyncFunction \
    -H 'Content-Type: application/json' -d '{"PackageId": "CleanBean"}'
  ```

- Check the json file and the listing with the validator:
  <https://marketplace.umbraco.com/validate>.
- Problems with the Marketplace itself go to
  <https://github.com/umbraco/Umbraco.Marketplace.Issues/issues>.

### Before the first listing

- [ ] The repository is public.
- [ ] `CleanBean` is on nuget.org with the tag.
- [ ] The validator passes for `CleanBean`.
- [ ] Every screenshot address in `umbraco-marketplace.json` opens in a
      browser.
- [ ] The listing shows the readme, screenshots, category (Themes & Starter
      Kits), and "Umbraco 17" beside "Umbraco 19" once a 17 version is on
      nuget.org.

## How the two majors share one listing

There is one Marketplace listing for `CleanBean`, covering both majors. The
Marketplace works out from each version's Umbraco dependency which Umbraco
majors the package supports: `[17.9.0, 18.0.0)` on the 17 versions and
`[19.0.0, 20.0.0)` on the 19 versions.
