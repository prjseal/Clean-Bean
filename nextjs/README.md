# Clean Bean headless demo (Next.js)

A small Next.js site that shows the Clean Bean starter kit working headless.
Umbraco holds the content. This site reads it through the kit's JSON API
(the `CleanBean.Headless` project) and refreshes its cache when Umbraco tells
it that content has changed.

It is a demo, not a second copy of the website. It has four pages:

| Page | What it shows |
|---|---|
| `/` | What this is, with links to the other pages |
| `/menu` | The menu: groups, categories, items, price, calories and dietary tag |
| `/search?q=` | Search over menu items and pages |
| `/contact` | A contact form that posts to the contact endpoint |

It uses the Next.js App Router, plain JavaScript and one small stylesheet.
There are no UI libraries.

## Run it

You need Node 20.9 or later.

1. Start a Clean Bean site. From the repository root:
   `tools/start-site.sh template/CleanBean.Site 39191 44391`
2. In this folder, copy `.env.example` to `.env.local` and fill it in.
3. Run `npm install`.
4. Run `npm run dev` and open <http://localhost:3939>.

For a production build, run `npm run build` and then `npm run start`. Both
`dev` and `start` use port 3939.

The build does not need the Umbraco site. No page is fetched at build time.
Every page is rendered when it is asked for.

If the Umbraco site is down, each page still loads and says "The Umbraco site
is not answering at" followed by the address it tried.

## Environment variables

| Name | Default | What it is |
|---|---|---|
| `UMBRACO_URL` | `http://localhost:39191` | Where the Clean Bean site answers. Only the Next.js server calls it |
| `NEXTJS_REVALIDATE_WEBHOOK_SECRET` | none | The shared secret for the revalidation hook. It must match `NextJs:Revalidate:WebHookSecret` on the Umbraco site |

Put them in `.env.local`, which is not committed. Never put a real secret in
a committed file.

If the secret is not set, the hook refuses every call with a 503.

## The API calls

All calls are made by the Next.js server, in `lib/umbraco.js`. The browser
never talks to Umbraco, so the Umbraco site needs no CORS settings.

| Call | Used by | Cached |
|---|---|---|
| `GET /api/v1/menu/getMenu` | `/menu` | Yes, under the tag `menu` |
| `GET /api/v1/dictionary/getDictionaryTranslations` | Every page, for labels | Yes, under the tag `dictionary` |
| `GET /api/v1/search/getSearchResults?searchQuery=&page=` | `/search` | No |
| `POST /api/v1/contact/postContactForm` | `/contact`, through a server action | No |

Cached answers are kept for up to an hour, or until the revalidation hook
clears them.

### Labels from the dictionary

These dictionary keys are used when the Umbraco site has them. Each has a
fallback in the code.

`General.SkipToContent`, `Navigation.Menu`, `Search.Action`, `Search.Label`,
`Search.Placeholder`, `Search.NoResults`, `Menu.Kcal`, `Menu.Vegan`,
`Menu.Vegetarian`, `Forms.EmailPlaceholder`, `Contact.Sent`.

The contact form also looks for `Contact.Name`, `Contact.Email`,
`Contact.Message`, `Contact.Send`, `Contact.Sending` and `Contact.FixErrors`.
The kit does not ship these, so the fallbacks show until an editor adds them.

## The revalidation hook

The Umbraco site can tell this site to throw away cached data when an editor
publishes. The hook is `POST /api/revalidate`.

### Set up the Umbraco side

The settings are in the `NextJs:Revalidate` section of the Umbraco site's
configuration (the `NextJsRevalidateOptions` class).

| Setting | Value |
|---|---|
| `Enabled` | `true`. The hook is off by default |
| `WebHookUrls` | A JSON array of addresses, written as one string: `"[\"http://localhost:3939/api/revalidate\"]"` |
| `WebHookSecret` | A long random string. Use the same value for `NEXTJS_REVALIDATE_WEBHOOK_SECRET` here |

The kit's own `appsettings.json` points at port 3000. Change it to 3939 for
this site.

For local work, keep the secret out of `appsettings.json`. Use user secrets
or environment variables on the Umbraco site instead:

```
NextJs__Revalidate__Enabled=true
NextJs__Revalidate__WebHookUrls=["http://localhost:3939/api/revalidate"]
NextJs__Revalidate__WebHookSecret=<your secret>
```

### What Umbraco sends

A `POST` with a JSON body and two headers that matter:

- `Content-Type: application/json`
- `x-hub-signature-256: sha256=<hex>`, the HMAC SHA-256 of the exact body,
  keyed with the secret, in lower case hex.

The body is one of these:

| Body | When | What this site does |
|---|---|---|
| `{"updateMenu":true}` | A menu item or the Menu page is published | Clears the `menu` tag |
| `{"updateLocalisation":true}` | A dictionary item is saved | Clears the `dictionary` tag |
| `{"updateNavigation":true}` | Home, one of its children or Site Settings is published | Revalidates every page |
| `{"contentPath":"/about/"}` | Any page is published. The value is its Umbraco path | Revalidates that path |
| `{"isUnpublished":true}` | Content is unpublished | Clears both tags and revalidates every page |
| `{"isTrashed":true}` | Content is moved to the recycle bin | The same |
| `{"isDeleted":true}` | Content is deleted | The same |

### What the hook answers

| Status | Meaning |
|---|---|
| 200 | Done. The body lists the tags and paths, for example `{"revalidated":true,"tags":["menu"],"paths":[]}` |
| 400 | The signature was right but the body was not a JSON object |
| 401 | The signature is missing or wrong |
| 503 | `NEXTJS_REVALIDATE_WEBHOOK_SECRET` is not set on this site |

### Try it by hand

```
body='{"updateMenu":true}'
sig="sha256=$(printf '%s' "$body" | openssl dgst -sha256 -hmac "$NEXTJS_REVALIDATE_WEBHOOK_SECRET" | awk '{print $NF}')"
curl -X POST http://localhost:3939/api/revalidate \
  -H 'Content-Type: application/json' \
  -H "x-hub-signature-256: $sig" \
  -d "$body"
```

## Test ids

The main elements have `data-testid` attributes, so tests do not depend on
text or class names.

| Where | Test id | What it is |
|---|---|---|
| Every page | `site-brand` | The Clean Bean link in the header |
| | `site-nav`, `nav-menu`, `nav-search`, `nav-contact` | The navigation and its links |
| | `page-title` | The page's `h1` |
| | `api-down` | The "not answering" message |
| Home | `home-links` | The list of links |
| | `home-link-menu`, `home-link-search`, `home-link-contact` | Each link |
| Menu | `menu-group`, `menu-group-name` | Food or Drinks, and its heading |
| | `menu-category`, `menu-category-title` | A category and its heading. The category's `id` is the API's `anchorId` |
| | `menu-item` | One menu row |
| | `menu-item-name`, `menu-item-price`, `menu-item-kcal`, `menu-item-tag` | The parts of a row. Calories and tag are left out when the item has none |
| | `menu-empty` | Shown when the API answers but has no menu (a 404) |
| Search | `search-form`, `search-input`, `search-submit` | The form |
| | `search-menu-items`, `search-pages` | The two result sections |
| | `search-result` | One result. `data-result-type` is `menu-item` or `page` |
| | `search-result-name`, `search-result-url` | The result's name, and a page's Umbraco path |
| | `search-no-results` | Shown when nothing matched |
| | `search-pager`, `search-previous`, `search-next` | Paging for page results |
| Contact | `contact-form` | The form |
| | `contact-name`, `contact-email`, `contact-message`, `contact-submit` | The fields and the button |
| | `contact-error` | The error box above the form |
| | `contact-field-error` | One field's messages from the API. `data-field` is `name`, `email` or `message` |
| | `contact-success` | The message after a send. It replaces the form |

On the contact page, `api-down` can appear twice: once above the form when
the page loads, and once inside the form if a send fails because Umbraco did
not answer.

## Files

| File | Job |
|---|---|
| `lib/umbraco.js` | Every API call, the cache tags and the price format |
| `components/ApiDown.js` | The "not answering" message |
| `app/layout.js`, `app/globals.css` | The shell and the stylesheet |
| `app/page.js`, `app/menu/page.js`, `app/search/page.js` | The pages |
| `app/contact/page.js`, `ContactForm.js`, `actions.js` | The contact page, its form and its server action |
| `app/api/revalidate/route.js` | The revalidation hook |
| `public/fonts/` | The two brand fonts, copied from the Umbraco site |
