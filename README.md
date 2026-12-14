# Clean Bean starter kit for Umbraco

![Clean Bean](template/images/logo.png)

Clean Bean is a starter kit for Umbraco: the website of a small coffee shop,
ready to run and ready to change. It is the site built in the Clean Bean
tutorial series, packaged in the same way as the
[Clean starter kit](https://github.com/prjseal/Clean).

Watch the [Umbraco 19 tutorial series](https://www.youtube.com/playlist?list=PLfecKiYUSeTE)
on YouTube to see how it was built, step by step.

[![The Umbraco 19 tutorial series on YouTube](https://i.ytimg.com/vi/q9QEuh4i-1M/maxresdefault.jpg)](https://www.youtube.com/playlist?list=PLfecKiYUSeTE)

What you get:

- **Pages built from blocks.** Home, Menu, About, Gallery, Contact, legal pages
  and a "Sections" page that shows every block.
- **A menu from the Library.** Each food and drink item is a reusable element
  with a price, calories and a dietary tag. (Umbraco 19. See the feature guide.)
- **Site search** over pages and menu items, on Umbraco Search.
- **A contact form** that stores each message and emails it to you.
- **A member area.** Register, log in, reset a password, save a usual order,
  place an order and message the café.
- **A Café section in the backoffice** where staff work through orders and
  answer messages.
- **A headless API** for the menu, search, dictionary items and the contact
  form, with Next.js revalidation hooks.
- **Security set up for you.** Security headers, rate limited forms, a branded
  404 and error page, and authenticator app two-factor login for backoffice users.

![The Clean Bean home page](docs/images/home.jpg)

| The member dashboard | The Café section in the backoffice |
|---|---|
| ![A member's dashboard](docs/images/dashboard.png) | ![The Café section's Orders dashboard](docs/images/cafe-orders.png) |

## Documentation

| Page | Read it to |
|---|---|
| [Getting started](docs/getting-started.md) | Install the kit, take your first steps and get ready to go live |
| [Configuration](docs/configuration.md) | Look up every setting and its default |
| [Feature guide](docs/features.md) | See what the kit does and where each part lives |
| [Content model](docs/content-model.md) | Find your way around the document types, blocks and Library |
| [Members and the Café section](docs/members-and-cafe.md) | Understand ordering, messages, staff and two-factor login |
| [Headless API](docs/headless-api.md) | Call the API and wire up Next.js |
| [Customising](docs/customising.md) | Keep your changes and make the kit yours |
| [Upgrading and versions](docs/upgrading.md) | Update the packages, or remove the kit |
| [Troubleshooting](docs/troubleshooting.md) | Fix the common problems |
| [Releasing](docs/releasing.md) | Publish to nuget.org and the Umbraco Marketplace (maintainers) |

## Versions

All packages in a release share one version number. The major version matches
the Umbraco major. Minor and patch numbers belong to Clean Bean.

| Clean Bean | Umbraco | .NET | Branch |
|---|---|---|---|
| 19.0.0-beta01 (not yet released) | 19.0.0 | 11 | `main` |
| 17.0.0-beta01 (not yet released) | 17.8.3 | 10 | `dev/v17` |

## Install

There are two ways in. Pick the package to add Clean Bean to a new Umbraco
site. Pick the template to get the whole solution, with the code in projects
you can read and change.

### Option 1: the NuGet package

```bash
dotnet new install Umbraco.Templates::19.0.0
dotnet new umbraco -n MyCafe --friendly-name "Administrator" --email "admin@example.com" --password "1234567890" --development-database-type SQLite
cd MyCafe
dotnet add package CleanBean --prerelease
dotnet run
```

Use it on a new, empty site. On the first start the package imports the
document types, pages, menu and photos and publishes them. Leave out
`--prerelease` once 19.0.0 is released.

### Option 2: the dotnet template

```bash
dotnet new install Umbraco.Community.Templates.CleanBean --prerelease
dotnet new umbraco-starter-cleanbean -n MyCafe
cd MyCafe
dotnet run --project MyCafe.Site
```

This makes a solution of six projects named after yours (`MyCafe.Site`,
`MyCafe.Core` and so on). The content comes from the uSync files in
`MyCafe.Site/uSync/` on the first start. The backoffice login is
`admin@example.com` with the password `1234567890`. Every site made from the
template starts with that login and a development API user (each site gets
its own secret for it and its own image signing key): work through
[Before you go live](docs/getting-started.md#before-you-go-live) before the
site goes anywhere public.

## A headless front end

`nextjs/` is a small Next.js site that shows the headless API working: the
menu, the search and the contact form, with the revalidation hook so that a
change published in Umbraco shows at once. Start a Clean Bean site, then:

```bash
cd nextjs
cp .env.example .env.local   # set UMBRACO_URL to your site
npm install
npm run dev                  # http://localhost:3939
```

See [nextjs/README.md](nextjs/README.md) for the hook's settings.

## After installing

**Log in to the backoffice** at `/umbraco` with the login you gave.

**Register a member.** Go to `/register/` on the site and fill in the form.
You are logged in straight away and land on the member dashboard. Save a usual
order, then place an order or send a message.

**Add a staff user.** No users or members ship with the kit. The install
creates a user group called "Café staff" that can see only the Café section.
In the backoffice go to Users, create a user and put them in "Café staff". The
Administrators group gets the Café section too, so your own login already has
it. Orders and messages from members appear there.

**Settings a package cannot set for you.** Add these to `appsettings.json`
(a site made from the template already has the `Cafe` section):

```json
{
  "Cafe": {
    "ContactForm": { "To": "you@your-cafe.example" },
    "RateLimits": { "AuthFormsPerMinute": 5, "ContactFormPerMinute": 5, "TrustCloudflare": false }
  },
  "Umbraco": {
    "CMS": {
      "Global": {
        "UseHttps": true,
        "Smtp": { "From": "noreply@your-cafe.example", "Host": "smtp.example", "Port": 587 }
      },
      "WebRouting": { "UmbracoApplicationUrl": "https://www.your-cafe.example" }
    }
  }
}
```

| Setting | What it does | Without it |
|---|---|---|
| `Cafe:ContactForm:To` | Where contact form messages are emailed | Messages are stored and shown to nobody by email |
| `Umbraco:CMS:Global:Smtp` | The mail server | No contact or password reset emails are sent |
| `Umbraco:CMS:Global:UseHttps` | Turns on HTTPS redirection and HSTS | The site answers on plain HTTP |
| `Umbraco:CMS:WebRouting:UmbracoApplicationUrl` | The address used in password reset links | The address of the request is used |
| `Cafe:RateLimits:*` | Form posts allowed per minute, per visitor | 5 a minute |
| `Cafe:RateLimits:TrustCloudflare` | Take the visitor's address from Cloudflare's header. Only behind Cloudflare | The connection's address is used |
| `Umbraco:CMS:Hosting:Debug` | `false` shows the branded error page | Developer error pages |

## Keeping your changes: switch to the code packages

The `CleanBean` package copies its views into `Views/` and its CSS and
JavaScript into `wwwroot/clean-bean/` every time you build. That is how they
arrive, but it also means a view you edit is overwritten by the next build.

Once the site has started for the first time and the content is in, swap the
starter kit for the code packages. The views and assets stay where they are,
and are now yours:

```bash
dotnet remove package CleanBean
dotnet add package CleanBean.Core --prerelease
dotnet add package CleanBean.Membership --prerelease
dotnet add package CleanBean.Backoffice --prerelease
dotnet add package CleanBean.Headless --prerelease
```

Leave out any you do not want: Membership (the member area), Backoffice (the
Café section and two-factor login) and Headless (the API) each depend only on
Core. To put the swap off, set `<CleanBeanSkipCopy>true</CleanBeanSkipCopy>` in
your project file and the copying stops.

A site made from the template has none of this: the views are in your site
project from the start.

## The packages

| Package | What is in it |
|---|---|
| `CleanBean` | The starter kit: views, assets, and the content import. Install this one |
| `CleanBean.Core` | Contact form, site search, security headers, rate limiting, the 404 finder, the café's database tables |
| `CleanBean.Membership` | Register, log in, password reset, usual order, orders and messages |
| `CleanBean.Backoffice` | The Café section and authenticator app two-factor login |
| `CleanBean.Headless` | The headless API and Next.js revalidation |
| `Umbraco.Community.Templates.CleanBean` | The `dotnet new` template |

## Working on the starter kit itself

See [CLAUDE.md](CLAUDE.md) for the layout and the routines: building the
packages, running the two install tests, regenerating the models and
rebuilding the CSS and JavaScript.

Bugs found in Umbraco along the way are written up in
[umbraco-bugs/](umbraco-bugs/README.md).

## Licence

MIT. See [LICENSE](LICENSE).
