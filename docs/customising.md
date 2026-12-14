# Customising

Clean Bean is meant to be changed. This page explains how to make it yours
without losing your work: views, styles, scripts, blocks, wording, and leaving
out the parts you do not need.

## Keeping your changes

How you keep your changes depends on how you installed the kit.

### Template install: nothing to do

Every file is in your solution from the start. Change what you like and commit
it. Nothing is copied over your files when you build.

### Package install: swap to the code packages

The `CleanBean` package copies its views into `Views/` and its CSS, JavaScript
and fonts into `wwwroot/clean-bean/` **before every build**. A file is only
copied when it differs from the package's copy, which means a view you have
edited is put back the next time you build.

That is how the files arrive. Once the site has started for the first time and
the content is in, swap the starter kit package for the code packages. The
views and assets stay where they are and are yours from then on:

```bash
dotnet remove package CleanBean
dotnet add package CleanBean.Core --version "17.*-*"
dotnet add package CleanBean.Membership --version "17.*-*"
dotnet add package CleanBean.Backoffice --version "17.*-*"
dotnet add package CleanBean.Headless --version "17.*-*"
```

The version range keeps you on the releases for Umbraco 17 (use `"17.*"` once
17.0.0 is out). Use the same version for all four. Leave out any you do not want (see
[Leaving parts out](#leaving-parts-out)).

Removing `CleanBean` does not remove anything from your site: the content,
document types, media, views and assets all stay. It only stops the copying,
and the content import, which has already run, will not run again.

If you would rather keep the `CleanBean` package for now, stop the copying
with a property in your site's project file:

```xml
<PropertyGroup>
  <CleanBeanSkipCopy>true</CleanBeanSkipCopy>
</PropertyGroup>
```

## Where things are

Paths are relative to the site project (`MyCafe.Site` in a template install,
your Umbraco project in a package install).

| To change | Edit |
|---|---|
| The page shell: `<head>`, header, footer, scripts | `Views/Shared/_Layout.cshtml` and `Views/Partials/Site/` |
| A page type | `Views/<documentTypeAlias>.cshtml`, for example `Views/menuPage.cshtml` |
| A block | `Views/Partials/blockgrid/Components/<blockAlias>.cshtml` |
| A menu row | `Views/Partials/Shared/_MenuRow.cshtml` |
| Opening hours, map, newsletter form | `Views/Partials/Shared/` |
| Meta tags and Open Graph | `Views/Partials/Site/_Meta.cshtml` |
| Structured data | `Views/Partials/StructuredData/` |
| Icons | `Views/Partials/Icons/<name>.cshtml`, one inline SVG each |
| Styles | `wwwroot/clean-bean/style.css` |
| Scripts | `wwwroot/clean-bean/*.js` |
| Fonts and favicon | `wwwroot/clean-bean/fonts/`, `wwwroot/clean-bean/favicon.svg` |
| Wording on buttons and forms | The **Translation** section in the backoffice (no code change) |
| Café name, address, hours, social links | **Site Settings** in the content tree (no code change) |

The kit keeps its assets under `wwwroot/clean-bean/` so they cannot clash
with your own `style.css` or `script.js`.

## CSS and JavaScript

The files in `wwwroot/clean-bean/` are built. Their source is in the
[`frontend/`](https://github.com/prjseal/Clean-Bean/tree/dev/v17/frontend)
folder of the Clean Bean repository's `dev/v17` branch: plain CSS in layers (`tokens.css`,
`base.css`, then folders for components, blocks, sections and pages, pulled
together by `main.css`), plain JavaScript modules and two
self-hosted fonts, bundled with esbuild.

For a small change, edit the built `style.css` directly. For a larger one,
copy `frontend/` into your own repository and build from it:

```bash
cd frontend
npm install
npm run build
```

`build.mjs` writes into `template/CleanBean.Site/wwwroot/clean-bean/`. Change
`OUT` near the top of it to point at your own site.

The colours, type sizes and spacing are CSS custom properties in
`tokens.css`. Changing the brand usually means changing that file only.

## Adding or changing a block

1. In the backoffice, create an element type for the block's content (and
   another for its settings if it needs any). Reuse the settings compositions
   (alignment, flip, density, surface) where they fit.
2. Add the block to the **Page Builder Grid** data type (the Block Grid behind
   every page's Page Content).
3. Add a view at `Views/Partials/blockgrid/Components/<alias>.cshtml`. Copy a
   similar block's view as a start.
4. **Template install:** regenerate the models (Settings, Models Builder,
   Generate models), build, and commit the new models and the uSync files that
   changed.

The library projects never use generated models, so adding document types
cannot break them.

## Changing the code

In a **template** install the C# is in your solution:

| Project | Holds |
|---|---|
| `MyCafe.Core` | The contact form, site search, security headers, rate limiting, the 404 finder, the café tables |
| `MyCafe.Membership` | The member forms and their controllers |
| `MyCafe.Backoffice` | The Café section (`wwwroot/App_Plugins/CafeInbox`, plain JavaScript, no build step) and two-factor login |
| `MyCafe.Headless` | The headless API and revalidation |
| `MyCafe.Models` | The generated models |
| `MyCafe.Site` | The site: views, assets, uSync, settings |

In a **package** install the code is in the packages. Everything is
registered by composers, so you can add your own composers and notification
handlers alongside them. The source is on
[GitHub](https://github.com/prjseal/Clean-Bean/tree/dev/v17/template) if you
want to read it.

**Keep the names that start `Cafe`.** Configuration sections, the section
alias `Cafe.Section`, the API names and the plugin folder are called `Cafe...`
on purpose, so that renaming the template's projects does not touch them.

## Leaving parts out

Each feature beyond Core is its own package (or project), and each depends
only on Core:

| Leave out | And you lose |
|---|---|
| `CleanBean.Membership` | Register, log in, usual order, ordering and messages. Delete or unpublish the member pages too |
| `CleanBean.Backoffice` | The Café section and two-factor login. Members can still order and message, but nobody can see it |
| `CleanBean.Headless` | The headless API and Next.js revalidation |

In a package install, add only the code packages you want (see
[Keeping your changes](#keeping-your-changes)). In a template install, remove
the project reference from `MyCafe.Site.csproj` and the project from the
solution.

## Changing the language

The site is written in English (United Kingdom). A template site also keeps
English (United States), which every new Umbraco site starts with. To change
the language,
change the language in **Settings, Languages**, then the wording in
**Translation** and the content. The package install copies the dictionary
into whatever your default language is, so a site that starts in another
language still has every label, in English, ready to translate.
