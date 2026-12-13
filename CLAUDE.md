# Clean Bean starter kit

The Clean Bean coffee shop site as an installable Umbraco starter kit, laid out
like `prjseal/Clean`. The agreed plan is `plans/clean-bean-starter-kit-plan.md`;
its section 9 holds the owner's decisions.

- `main` is Umbraco 19 (net11.0, uSync 19, `uSync/v19/`).
- `dev/v17` is Umbraco 17 (net10.0, uSync 17, `uSync/v17/`). It is long lived
  and never merged to `main`.

British English in all documents, and no em or en dashes.

## Projects (`template/`)

| Project | Job |
|---|---|
| `CleanBean` | The installable package: build targets, the package import plan and the embedded `package.zip`. Not part of the template |
| `CleanBean.Site` | The dev site and what the template creates. uSync is its source of truth |
| `CleanBean.Core` | Contact form, site search, security headers, rate limiting, the café tables |
| `CleanBean.Membership` | Member forms: register, log in, password reset, usual order, orders, messages |
| `CleanBean.Backoffice` | The Café section and authenticator app 2FA (a Razor class library) |
| `CleanBean.Headless` | The headless API and Next.js revalidation |
| `CleanBean.Models` | Committed Models Builder output |

Core, Membership, Backoffice and Headless must not reference generated models:
in a package install the models are generated inside the host site. Only views
and `CleanBean.Site` may use them.

## Log Umbraco bugs in `umbraco-bugs/`

When work here turns up a bug in Umbraco CMS or one of its packages, write it
up in `umbraco-bugs/` (one markdown file per bug, plus a row in
`umbraco-bugs/README.md`). Do not file it: Paul does that.
