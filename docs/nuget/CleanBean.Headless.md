# CleanBean.Headless

A small JSON API for the [Clean Bean starter kit for Umbraco](https://github.com/prjseal/Clean-Bean), for a
separate front end such as Next.js:

| Endpoint | Returns |
|---|---|
| `GET /api/v1/menu/getMenu` | The menu: food and drinks, categories and items |
| `GET /api/v1/search/getSearchResults?searchQuery=` | Matching menu items and a page of matching pages |
| `GET /api/v1/dictionary/getDictionaryTranslations?culture=` | Every dictionary item in one language |
| `POST /api/v1/contact/postContactForm` | Stores and emails a contact message |

It has its own Swagger document, "Café headless API", listed at
`/umbraco/swagger`. It also sends signed revalidation messages to a Next.js
site when content is published (`NextJs:Revalidate`, off by default).

**You probably want the `CleanBean` package**, which installs the whole kit.
Add this package directly when you have swapped `CleanBean` for the code
packages. It depends on `CleanBean.Core`.

- [Headless API reference](https://github.com/prjseal/Clean-Bean/blob/dev/v17/docs/headless-api.md)
- [Next.js demo site](https://github.com/prjseal/Clean-Bean/tree/dev/v17/nextjs)

This version is for Umbraco 17. MIT licence. Major version matches
Umbraco's major.
