# Clean Bean Starter Kit for Umbraco

The website of a small coffee shop, ready to run and ready to change. It is
the site built in the Clean Bean tutorial series.

## Install

On a new, empty Umbraco 17 site:

```bash
dotnet add package CleanBean --version "17.*"
dotnet run
```

The first start imports the document types, pages, menu and photos and
publishes them. Or make a whole solution from the template:

```bash
dotnet new install Umbraco.Community.Templates.CleanBean
dotnet new umbraco-starter-cleanbean -n MyCafe
```

## What is in it

- Pages built from 23 Block Grid blocks
- A menu whose items are made once and picked wherever they are wanted
- Site search on Examine
- A contact form that stores and emails each message
- A member area: register, log in, save a usual order, place orders, message the café
- A Café section in the backoffice for orders and messages
- A headless API with Next.js revalidation
- Security headers, rate limited forms, authenticator app two-factor login

No users or members ship with the kit. The README shows how to register a
member, add a staff user and set up email:
https://github.com/prjseal/Clean-Bean#after-installing
