# Clean Bean starter kit template for Umbraco

A `dotnet new` template that creates a complete Umbraco solution from the
[Clean Bean starter kit](https://github.com/prjseal/Clean-Bean): the website of a small coffee shop, with a
menu, a member area, a Café section in the backoffice and a headless API.

![The Clean Bean home page](https://raw.githubusercontent.com/prjseal/Clean-Bean/main/docs/images/home.jpg)

## Use it

This version is for Umbraco 17 (.NET 10).

```bash
dotnet new install "Umbraco.Community.Templates.CleanBean::17.*-*"
dotnet new umbraco-starter-cleanbean -n MyCafe
cd MyCafe
dotnet run --project MyCafe.Site
```

You get six projects named after yours: `MyCafe.Site`, `MyCafe.Core`,
`MyCafe.Membership`, `MyCafe.Backoffice`, `MyCafe.Headless` and
`MyCafe.Models`. The first start installs the site and imports the content
from uSync (`MyCafe.Site/uSync/v17/`).

The development login is `admin@example.com` / `1234567890`, and the
development settings create an administrator API user. Change the login and
delete that user before the site leaves your machine. Each site gets its own
API secret and image signing key, so those need no change. See
[Before you go live](https://github.com/prjseal/Clean-Bean/blob/dev/v17/docs/getting-started.md#before-you-go-live).

The template version matches Umbraco's major: install `19.x` for Umbraco 19
and `17.x` for Umbraco 17. While the 17 template is in pre-release, `::17.*-*`
picks the newest one. Once 17.0.0 is out, use `::17.*`.

- [Getting started](https://github.com/prjseal/Clean-Bean/blob/dev/v17/docs/getting-started.md)
- [All the documentation](https://github.com/prjseal/Clean-Bean/blob/dev/v17/docs/README.md)

MIT licence.
