# Clean Bean Starter Kit for Umbraco

A complete website for a small coffee shop, ready to run and ready to change.
Clean Bean shows how a real Umbraco site fits together: pages built from
blocks, a menu kept in the Library, members who order and message the café,
and staff who handle it all in their own section of the backoffice.

**Works on Umbraco 19 and on Umbraco 17 LTS.** Clean Bean 19 is for Umbraco 19
and Clean Bean 17 is for Umbraco 17, the long term support release. Both have
the same pages, member area, Café section and API.

Watch the [Umbraco 19 tutorial series](https://www.youtube.com/playlist?list=PLfecKiYUSeTE)
on YouTube to see how it was built, step by step.

[![The Umbraco 19 tutorial series on YouTube](https://i.ytimg.com/vi/q9QEuh4i-1M/maxresdefault.jpg)](https://www.youtube.com/playlist?list=PLfecKiYUSeTE)

![The Clean Bean home page](https://raw.githubusercontent.com/prjseal/Clean-Bean/main/docs/images/home.jpg)

## What is in it

**For visitors**

- Home, Menu, Gallery, About and Contact pages, plus Privacy, Cookies, Terms
  and Accessibility
- A menu of food and drinks with prices, calories and vegetarian and vegan tags
- Site search over the pages and the menu
- A contact form that stores every message and emails it to you
- Opening hours, a map and the address on every page that needs them

**For members**

- Register, log in, and reset a forgotten password by email
- Save a usual order (drink, milk, size, extra shot, a bake, a note)
- Order it for pickup and follow its status
- Message the café and see staff replies

**For editors**

- 23 Block Grid blocks, all shown together on the Sections page
- Menu items picked into categories: reusable Library elements on Umbraco 19,
  content nodes on Umbraco 17
- Button labels and form messages in the dictionary, so wording changes need
  no developer
- Site settings for the café's name, address, hours and links in one place

**For staff**

- A **Café** section in the backoffice with an Orders dashboard and a
  Messages dashboard
- A **Café staff** user group that sees only that section

![The Café section's Orders dashboard](https://raw.githubusercontent.com/prjseal/Clean-Bean/main/docs/images/cafe-orders.png)

**For developers**

- A headless JSON API for the menu, search, dictionary and contact form, with
  its own OpenAPI document and Next.js revalidation
- Security headers, HTTPS and HSTS, rate limited forms, a branded 404 and
  error page, and authenticator app two-factor login for backoffice users
- Everything registered by composers: nothing to add to `Program.cs`
- Split into packages, so you can leave out the member area, the Café section
  or the API

## Install

Install the version whose major matches your Umbraco site. Without a version,
NuGet takes the newest release, which is for Umbraco 19 only.

**As a package**, into a new, empty Umbraco site.

Umbraco 19:

```bash
dotnet add package CleanBean --version "19.*"
dotnet run
```

Umbraco 17 LTS:

```bash
dotnet add package CleanBean --version "17.*-*"
dotnet run
```

The first start imports the document types, pages, menu and photos and
publishes them.

**As a template**, for a whole solution with all the code in your own
projects.

Umbraco 19:

```bash
dotnet new install "Umbraco.Community.Templates.CleanBean::19.*"
dotnet new umbraco-starter-cleanbean -n MyCafe
cd MyCafe
dotnet run --project MyCafe.Site
```

Umbraco 17 LTS:

```bash
dotnet new install "Umbraco.Community.Templates.CleanBean::17.*-*"
dotnet new umbraco-starter-cleanbean -n MyCafe
cd MyCafe
dotnet run --project MyCafe.Site
```

Clean Bean 17 is not on nuget.org yet: its first release will be
`17.0.0-beta01`. Until then the Umbraco 17 commands find nothing to install.

No users or members ship with the kit. The
[getting started guide](https://github.com/prjseal/Clean-Bean/blob/main/docs/getting-started.md) shows how to
register a member, add a staff user, set up email and get ready to go live.

## The packages

| Package | What is in it |
|---|---|
| `CleanBean` | The starter kit: views, assets and content. Install this one |
| `CleanBean.Core` | Contact form, search, security and the café's tables |
| `CleanBean.Membership` | The member area |
| `CleanBean.Backoffice` | The Café section and two-factor login |
| `CleanBean.Headless` | The headless API |
| `Umbraco.Community.Templates.CleanBean` | The `dotnet new` template |

Once your site is running, swap `CleanBean` for the code packages so your
own changes to the views are never overwritten.
[Find out how](https://github.com/prjseal/Clean-Bean/blob/main/docs/customising.md#keeping-your-changes).

## Versions

The major version matches Umbraco's major.

| Clean Bean | Umbraco | .NET |
|---|---|---|
| 19.x | 19 | 11 |
| 17.x | 17 LTS | 10 |

On Umbraco 17 the menu items are content nodes rather than Library elements,
and site search runs on Examine rather than Umbraco Search. Everything else is
the same. The
[README](https://github.com/prjseal/Clean-Bean#versions) lists the
differences.

## Documentation

- [Getting started](https://github.com/prjseal/Clean-Bean/blob/main/docs/getting-started.md)
- [Configuration](https://github.com/prjseal/Clean-Bean/blob/main/docs/configuration.md)
- [Feature guide](https://github.com/prjseal/Clean-Bean/blob/main/docs/features.md)
- [Headless API](https://github.com/prjseal/Clean-Bean/blob/main/docs/headless-api.md)
- [Customising](https://github.com/prjseal/Clean-Bean/blob/main/docs/customising.md)
- [Troubleshooting](https://github.com/prjseal/Clean-Bean/blob/main/docs/troubleshooting.md)

Clean Bean is free and open source under the MIT licence.
