# A first boot import that deletes the install's default language leaves every page a 404 until a restart

**Target repository:** KevinJump/uSync (it may belong in umbraco/Umbraco-CMS)
**Seen on:** Umbraco 17.5.1 with uSync 17.3.5, SQLite. Umbraco 19.0.0 with uSync 19.0.0 imports the same files without the fault
**Status:** not filed. Seen on 17.5.1. The kit now targets 17.8.3, and the fault has not been retested there without the workaround, so check it still happens before filing

## What happens

The uSync folder holds an `en-GB` language set as the default, and an
`en-us.config` that is an empty delete marker, because the site it was exported
from had removed en-US. A new Umbraco install has en-US as its default
language.

With `ImportOnFirstBoot` on, the import runs on the first start, reports no
errors, creates en-GB and deletes en-US. Every page is published. Then every
front-end request, `/` included, returns the 404 page. Restart the site and
every page is served.

Rebuilding the published cache from a handler after the import does not help.
Only a restart does.

## To reproduce

1. A new Umbraco 17.5.1 site on SQLite, unattended install, uSync 17.3.5 with
   `ImportOnFirstBoot`.
2. A uSync folder with content, a `Languages/en-gb.config` marked as default
   and a `Languages/en-us.config` delete marker.
3. Start the site and request `/`.

## Expected

Pages are served after the import without a restart, as they are on 19.

## Workaround in Clean Bean

The 17 branch's uSync folder has no delete marker for en-US, so a new site
keeps en-US beside the default en-GB.
