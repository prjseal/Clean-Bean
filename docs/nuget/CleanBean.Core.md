# CleanBean.Core

The core library of the [Clean Bean starter kit for Umbraco](https://github.com/prjseal/Clean-Bean): the
contact form, site search, security headers, rate limiting, the branded 404
and error pages, and the café's database tables.

**You probably want the `CleanBean` package**, which installs the whole kit
with its content. Add this package directly when you have swapped `CleanBean`
for the code packages to keep your own views, as the
[documentation](https://github.com/prjseal/Clean-Bean/blob/main/docs/customising.md#keeping-your-changes)
explains.

## What it adds

- The contact form: validation, storage in `cleanBeanContactSubmission`, and
  an email to `Cafe:ContactForm:To`.
- `ISiteSearchService`: search over pages and Library menu items.
- Security headers, HTTPS redirection and HSTS, and the branded error page,
  registered as an Umbraco pipeline filter.
- Per visitor rate limits for the member and contact forms (`Cafe:RateLimits`).
- A last chance content finder that serves the "Page Not Found" page.
- The `cleanBeanContactSubmission`, `cleanBeanOrder` and `cleanBeanMessage`
  tables, created on start.

Everything is registered by composers. Nothing needs adding to `Program.cs`.

- [Configuration](https://github.com/prjseal/Clean-Bean/blob/main/docs/configuration.md)
- [Feature guide](https://github.com/prjseal/Clean-Bean/blob/main/docs/features.md)

MIT licence. Major version matches Umbraco's major.
