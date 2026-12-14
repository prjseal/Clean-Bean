# CleanBean.Backoffice

Backoffice extensions for the [Clean Bean starter kit for Umbraco](https://github.com/prjseal/Clean-Bean):

- **The Café section**, with an Orders dashboard (move each order from
  Received to Ready to Collected) and a Messages dashboard (reply to members).
- **The Café staff user group**, which sees only the Café section, created on
  start. Administrators get the section too.
- **Authenticator app two-factor login** for backoffice users.

**You probably want the `CleanBean` package**, which installs the whole kit.
Add this package directly when you have swapped `CleanBean` for the code
packages, as the
[documentation](https://github.com/prjseal/Clean-Bean/blob/dev/v17/docs/customising.md#keeping-your-changes)
explains. It depends on `CleanBean.Core`. The backoffice files are served
from the package as static web assets: nothing is copied into your site.

![The Café section's Orders dashboard](https://raw.githubusercontent.com/prjseal/Clean-Bean/main/docs/images/cafe-orders.png)

*Taken on Umbraco 19. On Umbraco 17 the dashboard is the same, and the top
bar has no Library.*

- [Members and the Café section](https://github.com/prjseal/Clean-Bean/blob/dev/v17/docs/members-and-cafe.md)

This version is for Umbraco 17. MIT licence. Major version matches
Umbraco's major.
