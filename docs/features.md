# Clean Bean feature guide

What the starter kit does and where each part lives. Project names are the
ones in this repository. In a site made from the template they carry your own
project name.

This is the overview. Each area has a page of its own in the
[documentation](README.md): [content model](content-model.md),
[members and the Café section](members-and-cafe.md),
[headless API](headless-api.md) and [configuration](configuration.md).

## Content model

- **Home** is the root page. Every other page is a child of it, including
  **Site Settings**, which holds the navigation extras, the footer, the
  address, opening hours and social links.
- Pages are built in a **Block Grid**. There are 23 blocks: heroes (five
  kinds), intro, content section, feature grid, stats band, pull quote, team,
  timeline, FAQ, gallery, mosaic, menu teaser, menu cards, visit panel, call to
  action, newsletter and more. The "Sections" page shows each one.
- Views are in `CleanBean.Site/Views`, one partial per block under
  `Views/Partials/blockgrid/Components`.
- UI text (button labels, form messages) comes from **Dictionary** items, so an
  editor can change it. The items are written in English (United Kingdom).

## The menu

Each food or drink is a **Menu Item** node in the **Menu Items** folder under
Home, with a price, calories, a calorie note and a dietary tag (V or VE).
**Menu Category** blocks on the Menu page pick items from that folder, so one
item can appear in several places and has one price everywhere. A member's
usual order picks from the same items.

Menu items have no template, so they have no page of their own, and they are
left out of the navigation and the page results of the search. (On Umbraco 19
the items are Library elements. Umbraco 17 has no Library.)

## Search

`/search/` searches pages and menu items in Examine's External index. The
service is `SiteSearchService` in `CleanBean.Core`.

- **Categories and dietary labels.** A word that starts a menu category's name
  ("coffee", "bakery") or a dietary label ("vegan", "vegetarian") finds the
  items under it, though neither is part of an item's own text. Vegan items
  count as vegetarian. Other words narrow the list: "iced coffee" finds the
  iced drinks in the Coffee category. The labels are the `Menu.Vegan` and
  `Menu.Vegetarian` dictionary items, plus the English words.
- **Accents are ignored.** "cafe" finds "café" and "frappe" finds "Frappé".
  `SearchIndexComposer` gives the External index an analyzer that folds
  accents. A site that already exists keeps its old index until you rebuild
  it from the Examine Management dashboard in the Settings section.

## Contact form

The form on the Contact page validates on the server, stores the message in
the `cleanBeanContactSubmission` table, then emails it to the address in
`Cafe:ContactForm:To` with Reply-To set to the visitor. Storing comes first, so
a message is never lost if the email fails. Posts are rate limited per visitor.

## Member area (`CleanBean.Membership`)

- Register, log in, log out, forgotten password and reset by emailed link.
- A dashboard, **Your Usual** (drink, milk, size, extra shot, a bake, notes),
  **Place Order** (orders the saved usual), **Messages** (a thread with the
  café) and **Member Perks**.
- The member pages are protected for the "Customers" member group. The group
  and the protection are created on start, in code, because neither a package
  nor uSync carries them.
- The usual order is stored on the member, in six properties the kit adds to
  the Member type.
- Deleting a member deletes their orders and messages.
- Passwords need eight characters with a letter and a digit, and a locked out
  member waits ten minutes. Both are defaults set in code: any value you put
  under `Umbraco:CMS:Security` wins.

## Café section (`CleanBean.Backoffice`)

A backoffice section with two dashboards. **Orders** lists members' orders and
moves each from Received to Ready to Collected. **Messages** lists the threads
and lets staff reply; the member sees the reply with an unread badge.

The section is given to the "Café staff" user group (which sees nothing else)
and to Administrators. Its API is at `/umbraco/cafe-inbox/api/v1` and needs a
backoffice login with the section.

The same project adds authenticator app two-factor login for backoffice users.
A user turns it on from their profile.

## Headless API (`CleanBean.Headless`)

| Endpoint | What it returns |
|---|---|
| `GET /api/v1/menu/getMenu` | The menu: food and drinks, categories and items |
| `GET /api/v1/search/getSearchResults?searchQuery=` | Matching menu items and a page of matching pages |
| `GET /api/v1/dictionary/getDictionaryTranslations?culture=` | Every dictionary item in one language |
| `POST /api/v1/contact/postContactForm` | Stores and emails a contact message, as the page's form does |

They have their own Swagger document, "Café headless API", listed at
`/umbraco/swagger` next to Umbraco's own. Umbraco's Content Delivery API is
separate and is not switched on by the kit.

**Next.js revalidation.** With `NextJs:Revalidate:Enabled` set to `true`, the
kit posts a small signed message to each address in `WebHookUrls` when content
is published, unpublished, trashed or deleted, when a menu item is published
and when a dictionary item is saved. The message is signed with HMAC SHA-256
using `WebHookSecret`, in the `x-hub-signature-256` header. Nothing is sent
until `WebHookSecret` is set: use a long random value, the same on both sites.

**A Next.js site to try it with.** The `nextjs/` folder at the root of the
repository is a small Next.js site that reads all four endpoints (menu, search,
dictionary, contact form) and has the revalidation hook. Its own README says
how to run it. `tools/test-nextjs.sh` starts it beside the dev site and proves
the lot, down to a price changed in the backoffice appearing on the Next.js
menu.

## Security (`CleanBean.Core`)

- Security headers on every front-end response (`X-Content-Type-Options: nosniff`
  and `X-Frame-Options: SAMEORIGIN`, so only the site itself can frame its pages,
  which the backoffice preview needs). Turn them off with `Cafe:Security:Headers`
  if your host already sends them.
- HTTPS redirection and HSTS when `Umbraco:CMS:Global:UseHttps` is on.
- Rate limits on the contact form and on the member forms.
- A branded 404 page (the "Page Not Found" page in the content tree) and a
  branded error page when `Hosting:Debug` is off.
- The Kestrel `Server` header is removed.

All of it is registered by composers in the library projects, so it works in a
package install with nothing added to `Program.cs`.

## CSS and JavaScript

The source is in `frontend/` (plain CSS in layers, plain JavaScript modules,
two self-hosted fonts). `npm run build` there bundles it with esbuild into
`CleanBean.Site/wwwroot/clean-bean/`. The built files are committed, so you
only need Node to change the design.
