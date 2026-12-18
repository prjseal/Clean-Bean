# Configuration

Every setting Clean Bean reads, what it does and what happens when you leave
it out. Settings go in `appsettings.json` (or `appsettings.Production.json`,
environment variables, user secrets or any other .NET configuration source).
In environment variables, write `:` as `__`, for example
`Cafe__ContactForm__To`.

Nothing here is required to start the site. A package install works with no
settings at all, and a site made from the template already has the `Cafe` and
`NextJs` sections with safe values.

## Everything in one place

```json
{
  "Cafe": {
    "ContactForm": {
      "To": "hello@your-cafe.example"
    },
    "RateLimits": {
      "AuthFormsPerMinute": 5,
      "ContactFormPerMinute": 5,
      "TrustCloudflare": false
    },
    "Security": {
      "Headers": true,
      "ErrorPage": true,
      "HttpsRedirection": true
    }
  },
  "NextJs": {
    "Revalidate": {
      "Enabled": false,
      "WebHookUrls": "[\"https://your-next-site.example/api/revalidate\"]",
      "WebHookSecret": ""
    }
  },
  "Umbraco": {
    "CMS": {
      "Global": {
        "UseHttps": true,
        "Smtp": {
          "From": "noreply@your-cafe.example",
          "Host": "smtp.your-provider.example",
          "Port": 587,
          "Username": "",
          "Password": ""
        }
      },
      "WebRouting": {
        "UmbracoApplicationUrl": "https://www.your-cafe.example"
      },
      "Hosting": {
        "Debug": false
      }
    }
  }
}
```

## Email

| Setting | What it does | Default |
|---|---|---|
| `Cafe:ContactForm:To` | The address contact form messages are emailed to. Reply-To is set to the visitor, so you can answer from your mail program | None |
| `Umbraco:CMS:Global:Smtp` | Umbraco's mail server settings: `From`, `Host`, `Port`, `Username`, `Password`, `SecureSocketOptions` | None |
| `Umbraco:CMS:WebRouting:UmbracoApplicationUrl` | The address used to build password reset links | The address of the request |

The contact form always stores the message first, in the
`cleanBeanContactSubmission` table, and only then tries to email it. If SMTP
or `Cafe:ContactForm:To` is missing, or the send fails, the visitor still sees
the "sent" message and the log says the message was stored but not emailed.
Nothing is lost.

Without SMTP, members cannot reset a forgotten password: the form still says
"check your email", so it never reveals whether an account exists, but no
email goes out.

For local testing, `acceptance/mail-sink.js` in the repository is a tiny SMTP
server that keeps every email in memory (SMTP on port 2525, a JSON view on
port 37418).

## Rate limits

The member forms (register, log in, forgotten password, reset password) and
the contact form are rate limited per visitor, in fixed one minute windows.
They have separate buckets, so a burst of contact messages cannot lock
someone out of logging in. A visitor over the limit gets a plain 429 page:
"Too many attempts from this connection. Please wait a minute and try again."

| Setting | What it does | Default |
|---|---|---|
| `Cafe:RateLimits:AuthFormsPerMinute` | Member form posts allowed per visitor per minute | 5 |
| `Cafe:RateLimits:ContactFormPerMinute` | Contact form posts (from the page or the headless API) per visitor per minute | 5 |
| `Cafe:RateLimits:TrustCloudflare` | Take the visitor's address from Cloudflare's `CF-Connecting-IP` header | `false` |

**Only turn on `TrustCloudflare` when every request reaches the site through
Cloudflare.** Otherwise anyone can send the header and pick their own address,
which defeats the limit.

## Security

These are registered by `CleanBean.Core`, so they work in a package install
without touching `Program.cs`.

| Setting | What it does | Default |
|---|---|---|
| `Cafe:Security:Headers` | Adds security headers to every front-end response (not `/umbraco`): `X-Content-Type-Options: nosniff`, `X-Frame-Options: SAMEORIGIN`, `Referrer-Policy`, `Permissions-Policy`, an enforced `frame-ancestors 'self'` (same-origin framing is allowed so the backoffice preview works) and a full Content Security Policy in report-only mode. Turn it off if your host already sends them | `true` |
| `Cafe:Security:ErrorPage` | Shows the branded "Something went wrong" page for unhandled errors when `Umbraco:CMS:Hosting:Debug` is `false` | `true` |
| `Cafe:Security:HttpsRedirection` | Redirects HTTP to HTTPS and sends HSTS, when debug is off | The value of `Umbraco:CMS:Global:UseHttps` |
| `Umbraco:CMS:Global:UseHttps` | Umbraco's own setting: secure cookies, and here also HTTPS redirection and HSTS | `false` |
| `Umbraco:CMS:Hosting:Debug` | `true` shows developer error pages. `false` shows the branded page | `false` |

HSTS starts with a short `max-age` of one hour, so a mistake on a new
certificate cannot lock visitors out for long. Raise it in your own code once
the site is stable on HTTPS.

The kit also removes Kestrel's `Server` header. IIS adds its own, which only
IIS configuration can remove.

## Defaults set in code

A package cannot ship `appsettings.json`, so the kit sets these in code. Each
one gives way the moment you set the same value yourself.

| Setting | Kit's value | Umbraco's own default | Why |
|---|---|---|---|
| `Umbraco:CMS:Security:MemberPassword` | 8 characters, at least one digit (the forms also ask for a letter) | 10 characters | The register and reset forms promise 8 |
| `Umbraco:CMS:Security:MemberDefaultLockoutTimeInMinutes` | 10 | 43200 (30 days) | The log in form tells a locked out member to wait ten minutes |
| `Umbraco:CMS:Global:HideTopLevelNodeFromPath` | `true` | The root page's name stays in addresses (`/home/menu/`) | Addresses start below Home: `/menu/`, not `/home/menu/` |

If you set any part of `MemberPassword` yourself, the kit sets none of it, so
give every rule you want.

## Headless API and Next.js revalidation

| Setting | What it does | Default |
|---|---|---|
| `NextJs:Revalidate:Enabled` | Sends a revalidation message when content changes | `false` |
| `NextJs:Revalidate:WebHookUrls` | A JSON array of addresses, written as one string: `"[\"https://a.example/api/revalidate\"]"` | None |
| `NextJs:Revalidate:WebHookSecret` | The shared secret each message is signed with (HMAC SHA-256, in `x-hub-signature-256`) | Empty. Nothing is sent while it is empty |

Keep the secret out of source control: use user secrets locally and your
host's secret store in production. The [headless API](headless-api.md#nextjs-revalidation)
page describes the messages.

## Image URL signing

`Umbraco:CMS:Imaging:HMACSecretKey` signs the image crop URLs so nobody can
ask your site to make thousands of new crops.

- **Package install:** your site already has its own key, from
  `dotnet new umbraco`. Nothing to do.
- **Template install:** `dotnet new` gives each site its own key, in
  `appsettings.json`. Nothing to do. To change it, any long random value
  encoded as Base64 will do:

  ```bash
  openssl rand -base64 64 | tr -d '\n'
  ```

## Settings in a template site

A site made from the template also has, in `MyCafe.Site/appsettings.json`:

| Setting | Value | Why |
|---|---|---|
| `Umbraco:CMS:ModelsBuilder:ModelsMode` | `SourceCodeManual`, into `MyCafe.Models` | The generated models are committed and compiled with the solution |
| `Umbraco:CMS:Unattended:UpgradeUnattended` | `true` | Database upgrades run on start, without the upgrade screen |
| `Umbraco:CMS:Security:AllowConcurrentLogins` | `false` | A backoffice user is logged in in one place at a time |
| `Umbraco:CMS:Content:ContentVersionCleanupPolicy:EnableCleanup` | `true` | Old content versions are cleaned up |

`appsettings.Development.json` is only read when `ASPNETCORE_ENVIRONMENT` is
`Development`. It holds:

| Setting | Value | Why |
|---|---|---|
| `Umbraco:CMS:Unattended` | Installs the site on the first start, with the login `admin@example.com` / `1234567890` | No install screen |
| `uSync:Settings:ImportOnFirstBoot` | `true` | Imports the whole site from `uSync/v17/` on the first start |
| `uSync:Command` | Adds an API user, `cleanbean-api@example.com`, with a client secret that `dotnet new` makes for each site | So `uSyncCli` and the Management API can be driven from scripts |
| `Cafe:RateLimits` | 60 a minute | So the tests can post forms back to back |
| `Umbraco:CMS:Hosting:Debug` | `true` | Developer error pages |
| `UmbracoApplicationUrl`, `BackOfficeHost` | `https://localhost:<port>` | The local address |

Every site made from the template starts with the same login, and the API
user is an administrator. Both are fine on your own machine. Before anyone else can reach
the site, change the administrator's password, delete the
`cleanbean-api@example.com` user (or give it a new secret) and remove the
`uSync:Command` section, and make sure the server does not run with
`ASPNETCORE_ENVIRONMENT=Development`.
