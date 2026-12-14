# Getting started

This page takes you from nothing to a running Clean Bean site, then through
the first things to do once it is up.

## What you need

- The **.NET 10 SDK** for Umbraco 17 (`dotnet --version` should print 10.x),
  with the 10.0.16 runtime or later (`dotnet --list-runtimes`). Umbraco 19
  needs the .NET 11 SDK and the 19 packages, from the `main` branch.
- Nothing else. The site runs on SQLite, so there is no database server to
  set up. Node is only needed if you change the CSS or JavaScript.

## Choose how to install

There are two ways in. Both give you the same site.

| | The NuGet package | The `dotnet new` template |
|---|---|---|
| Best for | Adding Clean Bean to a new Umbraco site you made yourself | Starting a new solution where you own all the code |
| What you get | One Umbraco project that references the Clean Bean packages | Six projects named after yours: Site, Core, Membership, Backoffice, Headless, Models |
| Where the code lives | In the packages. Views and assets are copied into your site | In your solution, ready to read and change |
| Where the content comes from | An Umbraco package migration, on the first start | uSync files, on the first start |

If you are not sure, pick the template: everything is in front of you from the
start and nothing is overwritten when you build.

## Option 1: the NuGet package

Make a new Umbraco 17 site, add the package and run it:

```bash
dotnet new install Umbraco.Templates::17.9.0
dotnet new umbraco -n MyCafe --friendly-name "Administrator" --email "admin@example.com" --password "1234567890" --development-database-type SQLite
cd MyCafe
dotnet add package CleanBean --version "17.*-*"
dotnet run
```

Use your own email address and a strong password in place of the examples.

The version range keeps you on the Clean Bean releases for Umbraco 17. Without
it, `dotnet add package` would pick the newest release, which is for Umbraco
19. While Clean Bean 17 is in pre-release the range is `17.*-*`. Once 17.0.0 is
out, use `--version "17.*"`.

On the first start the package:

1. Imports the document types, data types, templates, dictionary items,
   pages, menu items and photos, and publishes them. Umbraco 17.9.0 runs this
   import in the background once the site has started.
2. Adds six "usual order" properties to the Member type.
3. Copies the dictionary values into your site's default language.
4. Creates the café's three database tables (contact messages, orders and
   messages).
5. Creates the "Customers" member group and protects the member pages with
   it, and creates the "Café staff" user group.

This happens once. The package records that it ran and does not run again on
later starts.

**Install it on a new, empty site.** The package brings its own document
types, pages and Home node. On a site that already has content you would get
two home pages and possibly clashing aliases.

Before you change any views, read
[Keeping your changes](customising.md#keeping-your-changes): the `CleanBean`
package copies its views into your site on every build.

## Option 2: the `dotnet new` template

```bash
dotnet new install "Umbraco.Community.Templates.CleanBean::17.*-*"
dotnet new umbraco-starter-cleanbean -n MyCafe
cd MyCafe
dotnet run --project MyCafe.Site
```

`-n MyCafe` names the solution and its projects: `MyCafe.Site`, `MyCafe.Core`,
`MyCafe.Membership`, `MyCafe.Backoffice`, `MyCafe.Headless` and
`MyCafe.Models`, in `MyCafe.Template.sln`. The template picks free ports for
the site.

`::17.*-*` installs the newest template for Umbraco 17. Once 17.0.0 is out,
use `::17.*`. Without a version you get the template for Umbraco 19.

On the first start the site installs itself and uSync imports the whole site
from `MyCafe.Site/uSync/v17/`. The backoffice login comes from
`appsettings.Development.json`:

| | |
|---|---|
| Email | `admin@example.com` |
| Password | `1234567890` |

**Change both before the site goes anywhere but your own machine**, and see
[Before you go live](#before-you-go-live) for the other values to replace.

## The first start

The first start takes longer than the rest, while the content is imported
and the search index is built. When it is done the
console shows the address the site is listening on. Open it and you should see
the Clean Bean home page.

![The home page after the first start](images/home.jpg)

If the first start fails, see [Troubleshooting](troubleshooting.md#the-first-start).

## Your first steps

### Log in to the backoffice

Go to `/umbraco` and log in with the account you gave `dotnet new umbraco`, or
the template's account above. Your account is in the Administrators group,
which also has the Café section.

### Look around the content

- **Content** holds the pages under **Home**, **Site Settings** (the
  footer, address, opening hours and social links) and the **Menu Items**
  folder. Each food and drink is a Menu Item node in that folder.
- **Translation** holds the dictionary items behind button labels and form
  messages.

The [content model](content-model.md) page explains each of these.

### Register a member

No members ship with the kit. Go to `/register/` on the site, fill in the
form and tick the terms box. You are logged in straight away and land on the
member dashboard. From there:

1. **Your usual**: pick a drink, milk and size, and save.
2. **Place order**: choose a pickup time and order your usual.
3. **Messages**: send the café a message.

### Add a staff user

No backoffice users ship with the kit either. The install creates a user
group called **Café staff** that can see the Café section and nothing else.

1. In the backoffice go to **Users** and create a user.
2. Put them in the **Café staff** group (and take them out of any other).
3. Send them their invitation or set their password.

When they log in they see only the Café section, with the member's order under
**Orders** and the message under **Messages**.

![The Café section's Orders dashboard](images/cafe-orders.png)

*The screenshot was taken on Umbraco 19. On 17 the top bar has no Library.*

### Set up email

Without a mail server the contact form still stores each message, but nothing
is emailed and members cannot reset a forgotten password. Set the SMTP
settings and the address that receives contact messages, as shown in
[Configuration](configuration.md#email).

## Before you go live

Work through this list before a Clean Bean site is reachable from the
internet.

- [ ] Change the backoffice login. A template site starts with
      `admin@example.com` / `1234567890`.
- [ ] **Template sites only:** delete the `cleanbean-api@example.com` API
      user that `appsettings.Development.json` creates, or give it a new
      secret, and do not run the server with
      `ASPNETCORE_ENVIRONMENT=Development`. See
      [Configuration](configuration.md#settings-in-a-template-site).
- [ ] Run the server on the .NET 10.0.16 runtime or later
      (`dotnet --list-runtimes`). Earlier runtimes have a denial of service
      flaw (CVE-2026-128145).
- [ ] Set `Umbraco:CMS:Global:UseHttps` to `true`, which also turns on HTTPS
      redirection and HSTS.
- [ ] Set `Umbraco:CMS:WebRouting:UmbracoApplicationUrl` to the site's public
      address, so password reset links point to it.
- [ ] Set up SMTP and `Cafe:ContactForm:To`, then send yourself a contact
      message and a password reset to prove both.
- [ ] Set `Umbraco:CMS:Hosting:Debug` to `false` so visitors see the branded
      error page.
- [ ] If the site sits behind Cloudflare, set
      `Cafe:RateLimits:TrustCloudflare` to `true`. Leave it `false`
      everywhere else.
- [ ] Replace the café's name, address, opening hours, photos and legal pages
      (Privacy, Cookies, Terms, Accessibility) with your own. The legal pages
      are examples, not advice.
- [ ] If you use the headless API's revalidation hook, set a long random
      `NextJs:Revalidate:WebHookSecret` and keep it out of source control.
