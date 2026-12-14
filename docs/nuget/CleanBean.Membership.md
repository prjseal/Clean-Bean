# CleanBean.Membership

The member area of the [Clean Bean starter kit for Umbraco](https://github.com/prjseal/Clean-Bean): register,
log in, forgotten and reset password, a saved usual order, ordering for
pickup and a message thread with the café.

**You probably want the `CleanBean` package**, which installs the whole kit
with its content and member pages. Add this package directly when you have
swapped `CleanBean` for the code packages, as the
[documentation](https://github.com/prjseal/Clean-Bean/blob/dev/v17/docs/customising.md#keeping-your-changes)
explains. It depends on `CleanBean.Core`.

## What it adds

- Surface controllers and form models for every member form, with
  antiforgery checks and rate limits.
- The **Customers** member group, and public access on the member pages for
  it, created on start.
- Member password rules (eight characters, a letter and a number) and a ten
  minute lockout, as defaults your own settings override.

- [Members and the Café section](https://github.com/prjseal/Clean-Bean/blob/dev/v17/docs/members-and-cafe.md)

This version is for Umbraco 17. MIT licence. Major version matches
Umbraco's major.
