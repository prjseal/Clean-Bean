# Changelog

All packages in a release share one version number. The major version matches
the Umbraco major. Minor and patch versions belong to Clean Bean, so `19.1.0`
says nothing about Umbraco 19.1: the table in the README lists the Umbraco
version each release was built and tested on.

## 17.0.0 (15 December 2026)

The first stable release for Umbraco 17. It is 17.0.0-beta02 with these
content changes:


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

## 17.0.0-beta02 (14 December 2026)

Packaging and documents only. No code changes since 17.0.0-beta01.

- Every package depends on Umbraco `[17.9.0, 18.0.0)` instead of "17.9.0 or
  later". NuGet no longer lets Clean Bean 17 onto an Umbraco 18 or 19 site,
  and the Umbraco Marketplace shows it as Umbraco 17 only.
- Each package has its own readme on nuget.org, with links that work there.
  17.0.0-beta01 showed the repository's README, whose logo did not load.
- The full documentation, for Umbraco 17: getting started, configuration,
  content model, customising, members and the Café section, the headless API,
  troubleshooting and releasing.

## 17.0.0-beta01 (14 December 2026)

The starter kit for Umbraco 17, on the `dev/v17` branch. It does what
19.0.0-beta01 does, with these differences:

- Built and tested on Umbraco 17.9.0, .NET 10 and uSync 17.6.5.
- Security: Umbraco 17.9.0 still brings in `Microsoft.Bcl.Cryptography` 10.0.2
  (CVE-2026-128145, high) and `Microsoft.Extensions.Identity.Core` 10.0.14
  (CVE-2026-136581, moderate). `CleanBean.Core` references 10.0.16 of both,
  so every package and every site that installs them gets the fixed versions.
  Run sites on the .NET 10.0.16 runtime or later, which fixes the runtime's
  own copy.
- Umbraco 17.9.0 runs the package import in the background after the site
  starts, so the two member area provisioning passes now run at the same
  moment. They take turns, read the access rules from the database, and treat
  a rule that already exists as done. Without this, 2 in 3 package installs
  logged "Membership provisioning failed", although the pages were protected.
- Umbraco 17.9.0 marks `IEmailSender.CanSendRequiredEmail()` and
  `SendAsync(EmailMessage, string)` obsolete (4 build warnings). They still
  work and are left for now.
- Umbraco 17 has no Library, so each menu item is a node in a Menu Items
  folder under Home, picked with a Multi-Node Tree Picker. The items keep the
  keys they have on 19. The reusable "Come say hello" block is copied into the
  About and Gallery pages.
- Site search runs on Examine's External index, not Umbraco Search.
- The API documents are made with Swashbuckle, as Umbraco 17's own are.
- The root page's name is left out of addresses (`HideTopLevelNodeFromPath`),
  set in code so that a package install gets it.
- A new site keeps the en-US language beside the default en-GB.
- First boot guards for faults seen on 17 only (see `umbraco-bugs/`): the
  café tables are created outside any transaction and not by a migration plan,
  the staff user group is made on Umbraco's background queue, and the public
  access cache is checked after the member pages are protected.

Also new on this branch, and not yet on `main`:

- `nextjs/`, a small Next.js site that reads the headless API and takes the
  revalidation hook, with `tools/test-nextjs.sh` to prove it.
- The acceptance suite films every browser it opens and photographs the main
  steps (`RECORD=1`, on by itself in GitHub Actions). The workflows upload the
  videos, screenshots and reports as the `acceptance-evidence` artifact.

Brought over from `main` (19.0.0):

- Each site made with `dotnet new` gets its own development API client secret
  and its own image signing key (`Umbraco:CMS:Imaging:HMACSecretKey`), instead
  of sharing the ones in the template.
- The contact page puts the form and the location side by side, and closes
  with the same band as the Sections page's Visit panel.
- Site search finds menu items by category and dietary label: "vegan" lists
  the vegan items, "vegetarian" the vegetarian and vegan ones, and "coffee"
  the drinks in the Coffee category. "iced coffee" narrows to the iced ones.
- Site search ignores accents, so "cafe" finds "café". Examine's External
  index uses a culture invariant analyzer. A site that already exists keeps
  its old index until it is rebuilt from the Examine Management dashboard in
  the Settings section.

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
