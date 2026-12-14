# Headless API

`CleanBean.Headless` adds a small JSON API, so a separate front end (a
Next.js, Nuxt or mobile app) can show the menu, search the site, use the
dictionary wording and send contact messages. It also tells a Next.js site to
refresh its cache when an editor publishes.

The API is on by default in both kinds of install. It needs no login, because
everything it returns is already public on the website. Umbraco's own Content
Delivery API is separate, and the kit does not switch it on.

## Endpoints

All paths are relative to the site's address, for example
`https://www.your-cafe.example/api/v1/menu/getMenu`.

| Method and path | Returns |
|---|---|
| `GET /api/v1/menu/getMenu` | The whole menu |
| `GET /api/v1/search/getSearchResults` | Matching menu items and a page of matching pages |
| `GET /api/v1/dictionary/getDictionaryTranslations` | Every dictionary item in one language |
| `POST /api/v1/contact/postContactForm` | Stores and emails a contact message |

### Swagger

The endpoints have their own Swagger (OpenAPI) document, **Café headless API**
(`cafe-headless`), made by Swashbuckle as Umbraco 17's own documents are.
Open `/umbraco/swagger` and pick **Café headless API** from the list of
definitions to browse and try them. The document itself is at
`/umbraco/swagger/cafe-headless/swagger.json`, for generating a typed client.

## Menu

`GET /api/v1/menu/getMenu`

The menu as the Menu page shows it: two groups, Food and Drinks, each a list of
categories with their published items. 404 if the site has no Home or Menu
page.

```json
{
  "url": "/menu/",
  "groups": [
    {
      "name": "Food",
      "categories": [
        {
          "title": "Bakery",
          "anchorId": "heading-3962732a",
          "icon": "bakery-swirl",
          "note": "Baked in-house each morning, from the pastry case.",
          "items": [
            {
              "id": "f111cb23-d5f5-4f11-ae86-1d41f1109a01",
              "name": "Cinnamon Swirl",
              "price": 3.2,
              "kilocalories": 420,
              "kilocalorieNote": "",
              "dietaryTag": ""
            }
          ]
        }
      ]
    },
    { "name": "Drinks", "categories": [] }
  ]
}
```

| Field | Notes |
|---|---|
| `price` | A number in the site's currency. The website shows it with two places (`3.20`) |
| `kilocalories` | `null` when not given. 0 is a real value |
| `kilocalorieNote` | For example `whole loaf`. Empty when there is none |
| `dietaryTag` | `V` (vegetarian), `VE` (vegan) or empty |
| `icon` | The name of the category's icon in the site's icon set (`Views/Partials/Icons`) |
| `anchorId` | The id of the category's heading on the Menu page, for links such as `/menu/#heading-3962732a` |

## Search

`GET /api/v1/search/getSearchResults?searchQuery=latte&page=1&pageSize=10`

The same search as the site's Search page.

| Parameter | Default | Notes |
|---|---|---|
| `searchQuery` | none | The text to search for |
| `page` | 1 | The page of page results, starting at 1. Menu items are not paged |
| `pageSize` | 10 | Page results per page |

```json
{
  "term": "latte",
  "page": 1,
  "pageSize": 10,
  "pageCount": 1,
  "pagesTotal": 1,
  "menuItems": [
    {
      "id": "487e50a4-5198-44a6-87c8-2d0199f0235c",
      "name": "Latte",
      "price": 3.6,
      "group": "Drinks",
      "category": "Coffee",
      "anchorId": "heading-d57ea196"
    }
  ],
  "pages": [
    {
      "id": "61f9ef09-e332-4561-82b2-fe1ba3bd35af",
      "name": "Gallery",
      "url": "/gallery/",
      "title": "Gallery",
      "description": "Photos from inside Clean Bean: the window counter, latte art, morning light, the pastry case and the roastery shelf on Stoney Street."
    }
  ]
}
```

Pages with **No index** ticked are left out.

## Dictionary

`GET /api/v1/dictionary/getDictionaryTranslations?culture=en-GB`

Every dictionary item with its value in one language. Leave out `culture` for
the site's default language. An item with no value in that language returns
its key as the value, so a front end always has something to show.

```json
[
  { "id": "08414fb1-9e63-5fb0-a030-7746e0d65289", "key": "Messages.Sent", "value": "Sent. We'll reply here, usually the same day." },
  { "id": "58868efb-8e5b-5e4e-b4aa-e170f3ca0b3c", "key": "Contact", "value": "Contact" }
]
```

## Contact form

`POST /api/v1/contact/postContactForm`

```json
{
  "name": "Sam Example",
  "email": "sam@example.com",
  "message": "Do you have oat milk?"
}
```

| Field | Rules |
|---|---|
| `name` | Required, up to 200 characters |
| `email` | Required, a valid address, up to 254 characters |
| `message` | Required, 10 to 2,000 characters |

| Status | Meaning |
|---|---|
| 200 | `true`. The message was stored and, if email is set up, sent |
| 400 | A validation problem, with each field's messages under `errors` (example below) |
| 429 | Too many messages from this address. It shares the contact page's limit (`Cafe:RateLimits:ContactFormPerMinute`) |

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Name": ["Enter your name."],
    "Email": ["Enter a valid email address."],
    "Message": ["Write a message between 10 and 2,000 characters."]
  }
}
```

The message is handled exactly as the Contact page's form handles it: stored in
`cleanBeanContactSubmission`, then emailed to `Cafe:ContactForm:To` with
Reply-To set to the sender.

**Call it from your server, not the browser.** The API sends no CORS headers,
and the rate limit counts per address: if every visitor's message arrives
from your front end's server, they share one limit. The Next.js demo posts
through a server action for this reason. If you post from browsers directly,
add a CORS policy for your front end's origin in your own code.

## Next.js revalidation

When an editor changes content, the kit can tell a Next.js site to throw away
the pages and data it has cached, so the change shows at once.

Turn it on in the Umbraco site's settings:

```json
{
  "NextJs": {
    "Revalidate": {
      "Enabled": true,
      "WebHookUrls": "[\"https://your-next-site.example/api/revalidate\"]",
      "WebHookSecret": "a long random value, kept out of source control"
    }
  }
}
```

Nothing is sent until `WebHookSecret` has a value. Use the same value on the
Next.js site.

### What is sent

A `POST` to every address in `WebHookUrls`, with a JSON body and the header
`x-hub-signature-256: sha256=<hex>`: the HMAC SHA-256 of the exact body, keyed
with the secret, in lower case hex. Check the signature before you trust the
body.

| Body | Sent when |
|---|---|
| `{"updateMenu":true}` | A menu item or the Menu page is published |
| `{"updateLocalisation":true}` | A dictionary item is saved |
| `{"updateNavigation":true}` | Home, one of its children or Site Settings is published |
| `{"contentPath":"/about/"}` | Any page is published. The value is the page's path |
| `{"isUnpublished":true}` | Content is unpublished |
| `{"isTrashed":true}` | Content is moved to the recycle bin |
| `{"isDeleted":true}` | Content is deleted |

### A working example

The repository's [`nextjs/`](../nextjs/README.md) folder is a small Next.js
site that uses all four endpoints and has a revalidation route
(`app/api/revalidate/route.js`) that checks the signature. Copy what you need
from it.

## Leaving the API out

The API is its own package. To run a site without it:

- **Package install:** swap `CleanBean` for the code packages (see
  [Customising](customising.md#keeping-your-changes)) and do not add
  `CleanBean.Headless`.
- **Template install:** remove the project reference to `MyCafe.Headless`
  from `MyCafe.Site.csproj` and the project from the solution.
