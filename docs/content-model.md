# Content model

How the content is put together: the content tree, the document types, the
blocks pages are built from, the menu in the Library, the dictionary and the
member type. Aliases are given in `code` so you can find them in views and
uSync files.

![The Home page in the backoffice, built from blocks](images/backoffice-home.png)

## The content tree

```
Home                      homePage
├── Menu                  menuPage
├── Gallery               contentPage
├── About                 aboutPage
├── Contact               contactPage
├── Sections              contentPage    (shows every block)
├── Search                searchPage
├── Log in                loginPage
├── Register              registerPage
├── Forgot Password       forgotPasswordPage
├── Reset Password        resetPasswordPage
├── Dashboard             memberDashboardPage   (members only)
├── Your Usual            usualOrderPage        (members only)
├── Place Order           placeOrderPage        (members only)
├── Messages              messagesPage          (members only)
├── Member Perks          memberPerksPage       (members only)
├── Privacy, Cookies, Terms, Accessibility      contentPage
├── Page Not Found        notFoundPage
└── Site Settings         siteSettings
```

The member pages are protected for the **Customers** member group. The kit
sets that protection up in code on every start, so it survives a package
install and a uSync import, neither of which carries public access rules.

**Page Not Found** is shown for any address that has no page. You do not need
to configure it: the kit registers a last chance content finder that looks for
the first `notFoundPage`. A page set in `Umbraco:CMS:Content:Error404Collection`
still wins.

## Site Settings

**Site Settings** (`siteSettings`) is one node, a child of Home, that holds
what appears on every page:

| Group | Properties |
|---|---|
| Identity | `tagline`, `emailAddress`, `phoneNumber` |
| Address and map | `streetAddress`, `addressLocality`, `postalCode`, `latitude`, `longitude`, `largerMapLink` |
| Opening hours | `openingHours` (Opening Hours Item blocks: day label, opens at, closes at, display text), `hoursFootnote`, `showClosedBanner` |
| Navigation | `additionalNavLinks`, `legalLinks` |
| Newsletter | `newsletterHeading`, `newsletterBody` |

The address and hours are also written into the page as schema.org
structured data (`Views/Partials/StructuredData`).

## Compositions

Every page document type is made from compositions, so each property is
defined once:

| Composition | Properties | Used for |
|---|---|---|
| `navigationComposition` | `subMenuLinks` | The drop-down under a page's item in the main navigation |
| `pageHeaderComposition` | `eyebrow`, `pageTitle`, `subtitle` | The heading at the top of a page |
| `pageContentComposition` | `pageContent` | The Block Grid the page is built from |
| `seoComposition` | `metaTitle`, `metaDescription`, `canonicalUrlOverride`, `noIndex`, `noFollow` | Search engines |
| `openGraphComposition` | `ogTitle`, `ogImage` | Link previews on social media |
| `visibilityComposition` | `umbracoNaviHide` | Hides a page from the navigation |

`noIndex` also keeps a page out of the site search.

## Blocks

Pages with `pageContentComposition` are built in a **Block Grid** from 23
blocks. Each block has a content element type and, where it has options, a
settings element type (`...Settings`). The views are one partial per block in
`Views/Partials/blockgrid/Components/<alias>.cshtml`.

| Block | Alias | Content | Settings |
|---|---|---|---|
| Hero | `hero` | Eyebrow, heading, image | |
| Hero Bento | `heroBento` | Heading, copy, images | Flip |
| Hero Split | `heroSplit` | Heading, copy, image | Flip |
| Hero Stack | `heroStack` | Heading, copy, images | Alignment |
| Hero Statement | `heroStatement` | Heading, copy | Alignment |
| Intro | `intro` | Statement, body | |
| Content Section | `contentSection` | Section label, title, body | |
| Statement Split | `statementSplit` | Claim, body | Flip |
| About Band | `aboutBand` | Eyebrow, heading, body, with Stat Items inside | |
| Stats Band | `statsBand` | Stat Items (number, label) | Alignment |
| Feature Grid | `featureGrid` | Label, Feature Items (icon, title, body) | Density |
| Pull Quote | `pullquote` | Quote, attribution | Alignment |
| Team | `team` | Heading, Barista Bios (name, role, photo, bio) | |
| Timeline | `timeline` | Timeline Items (time, event, note) | Density |
| FAQ | `faq` | Headline, FAQ Items (question, answer) | Density |
| Gallery | `gallery` | Title, link, Gallery Items (photo) | |
| Mosaic | `mosaic` | Photos | Flip |
| Media Overlap | `mediaOverlap` | Image, card title, card body | Flip, surface |
| Menu Teaser | `menuTeaser` | Label, link, menu items | |
| Menu Cards | `menuCards` | Menu items | Surface |
| Visit Panel | `visitPanel` | Nothing: it shows the address, map and hours from Site Settings | Flip |
| Call to Action | `cta` | Heading, body, link | Alignment |
| Newsletter | `newsletter` | Nothing: it shows the heading and body from Site Settings | |

The settings come from four small compositions, so the same option means the
same thing on every block:

| Settings composition | Options |
|---|---|
| `alignmentSettingsComposition` | Centred, left aligned |
| `flipSettingsComposition` | Flip the layout left to right |
| `densitySettingsComposition` | Compact, row cards, single column |
| `surfaceSettingsComposition` | Dark ink background, dark ink cards |

The **Sections** page uses every block at least once. It is the quickest way
to see what each one looks like.

## The menu and the Library

![The menu items in the Library](images/library-tree.png)

Each food and drink is a **Menu Item** element (`menuItem`) in the Library,
in the **Menu** folder:

| Property | Alias | Notes |
|---|---|---|
| Name | | The item's name, as shown on the menu |
| Price | `price` | A decimal, shown with two places |
| Kilocalories | `kilocalories` | Blank means "not given". 0 is a real value |
| Kilocalorie note | `kilocalorieNote` | For example "whole loaf" |
| Dietary tag | `dietaryTag` | `V` (vegetarian), `VE` (vegan) or blank |

The **Menu** page (`menuPage`) has two lists of **Menu Category** blocks,
`foodCategories` and `drinksCategories`, plus `specials`. Each category has a
title, an icon, a note and an `items` picker that picks Menu Items from the
Library. Because the categories pick from the Library, one item can appear in
several places and always has one price. The Menu Teaser and Menu Cards
blocks pick from the same items, and so does a member's usual order.

The Library's **Reusable Blocks** folder holds blocks that more than one
page uses, such as "Come say hello". Edit one there and every page that uses
it changes.

The Library is new in Umbraco 19. On Umbraco 17 (the `dev/v17` branch) the
menu is modelled differently: see that branch's documents.

## Dictionary

Button labels, form messages and other fixed text come from **Dictionary**
items (Translation section), so an editor can change the wording without a
developer. There are 31 items, in English (United Kingdom), the site's only
language. The package install copies them into your site's default language,
whatever it is called.

The headless API returns the dictionary as one list, so a separate front end
can use the same wording: see [Headless API](headless-api.md#dictionary).

## Members

The kit uses Umbraco's own **Member** type and adds a **Your usual** group of
six properties:

| Alias | Holds |
|---|---|
| `usualDrink` | The key of the Menu Item picked as the drink |
| `usualMilk` | Whole, Oat, Almond or None |
| `usualSize` | Regular or Large |
| `usualExtraShot` | Yes or no |
| `usualAddBake` | Add the morning bake, yes or no |
| `usualNotes` | Free text for the barista |

The **Customers** member group is created on start, and every member who
registers through the site is put in it.

Orders and messages are not content. They live in the kit's own database
tables: see [Members and the Café section](members-and-cafe.md#where-the-data-lives).

## Models

The views use strongly typed models (`PublishedModels.HomePage` and so on):

- In a **template** site the models are committed in `MyCafe.Models`, generated
  in `SourceCodeManual` mode. After changing a document type, regenerate them
  (Settings, Models Builder, Generate models) and commit the result.
- In a **package** install Umbraco generates them inside your site, in
  whatever Models Builder mode your site is set to.

The library projects (Core, Membership, Backoffice, Headless) never use the
generated models. They read content by alias, so they work in both kinds of
install.
