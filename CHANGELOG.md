# Changelog

All packages in a release share one version number. The major version matches
the Umbraco major. Minor and patch versions belong to Clean Bean, so `19.1.0`
says nothing about Umbraco 19.1: the table in the README lists the Umbraco
version each release was built and tested on.

## 19.0.1 (15 December 2026)

Content changes only. No code changes since 19.0.0.

- The footer credit reads "© 2026 Paul Seal from codeshare.co.uk" (the year
  is the current year), with a link to codeshare.co.uk, instead of
  "© 2026 Clean Bean".
- Browser tab titles use "|" instead of an em dash: "About | Clean Bean" and
  "Clean Bean | Simple coffee, done properly." This covers the title the
  views build, the meta and Open Graph titles stored in the content, and the
  structured data names.
- The site now says plainly that Clean Bean is a fictional café: under the
  address on the contact page (Stoney Street is real, so nobody should go
  looking for it), in the About page intro, at the top of "Who we are" in the
  terms and the privacy policy, and on the register page, which also says no
  orders are made, nothing is charged, and not to reuse a real password.
- No em dashes anywhere on the site. Every one in the content, the views,
  the front-end scripts and the backoffice help text is now a comma, colon,
  full stop, semicolon or brackets, whichever reads right in its sentence.
- The café's phone number is now 020 7605 533 ("605533" is COFFEE written
  in numbers). It has one digit too few for a London number, so it can never
  reach a real phone. It replaces 020 7946 0857 everywhere, including the
  tel: links and the help text on the Phone Number field.

## 19.0.0 (14 December 2026)

The first public release, for Umbraco 19.0.0. Changes since the last beta:

- Each site made with `dotnet new` gets its own development API client secret
  and its own image signing key (`Umbraco:CMS:Imaging:HMACSecretKey`), instead
  of sharing the ones in the template.
- The first start of a new site no longer stalls for 30 seconds with
  "database is locked" in the log. The kit's start-up writes (the café tables,
  the Customers member group and member area protection, the Café staff group)
  now hold the database's write lock from their first statement, so Umbraco's
  own start-up writes can no longer leave them with a stale read. A fresh
  package install answers in about 11 seconds instead of 41.
- Site search finds menu items by category and dietary label: "vegan" lists
  the vegan items, "vegetarian" the vegetarian and vegan ones, and "coffee"
  the drinks in the Coffee category. "iced coffee" narrows to the iced ones.
- A package install now finds menu items in the site search. The import
  never added the Library elements to the search index, so a search for
  "latte" found only the Gallery page. The install now rebuilds that index.
- Site search ignores accents, so "cafe" finds "café".

## 19.0.0-beta02 (14 December 2026)

- The contact page closes with the same band as the Sections page's Visit
  Panel and Newsletter pairing: the address, opening hours and map on the
  left, and the contact form in the accent panel on the right. They stack on
  phones.

## 19.0.0-beta01 (14 December 2026)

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
- `nextjs/`, a small Next.js site that reads the headless API and takes the
  revalidation hook, with `tools/test-nextjs.sh` to prove it. No revalidate
  message is sent until `WebHookSecret` is set.
- The acceptance suite films every browser it opens and photographs the main
  steps (`RECORD=1`, on by itself in GitHub Actions). The workflows upload the
  videos, screenshots and reports as the `acceptance-evidence` artifact.
- Full documentation in `docs/`: getting started, configuration, content
  model, members and the Café section, headless API, customising, upgrading,
  troubleshooting and releasing, with screenshots in `docs/images/`.
- Each package has its own nuget.org readme (`docs/nuget/`), release notes link
  and copyright. The Umbraco Marketplace listing has screenshots, a full
  readme and links to the documentation.
- `CleanBean` depends on Umbraco `[19.0.0, 20.0.0)`, so nuget.org and the
  Marketplace show it as Umbraco 19 only.
- Security: Umbraco 19.0.0 brings in `Microsoft.Bcl.Cryptography` 10.0.2
  (CVE-2026-128145, high). `CleanBean.Core` references 11.0.1, so every
  package and every site that installs them gets the fixed version.
  `CleanBean.Headless` references `System.Security.Cryptography.Xml` 11.0.1,
  which clears three advisory warnings for a copy that ASP.NET Core 11
  replaces at run time anyway. Run sites on the .NET 11.0.1 runtime or later,
  which fixes the runtime's own copy.
- No users, members, orders or messages ship. The install creates the "Café
  staff" user group and the "Customers" member group.
