# Umbraco bugs found while building Clean Bean

Bugs in Umbraco CMS or its packages (Umbraco Search, uSync, the templates) that
turned up while working on this starter kit. Each has a file here with the
issue text ready to paste. They are written up here and not filed: Paul files
them.

| Bug | Target repository | Status | Workaround in Clean Bean |
|---|---|---|---|
| [A startup write on first boot waits 30 seconds, then fails with "database is locked"](sqlite-first-boot-write-waits-30s-then-fails.md) | umbraco/Umbraco-CMS | Not filed | The tables migration and the member area provisioning try again; staff provisioning runs after start |
| [A write on first boot can stop a new site for good](sqlite-first-boot-deadlock-on-17.md) (17 only) | umbraco/Umbraco-CMS | Not filed | Staff provisioning runs on Umbraco's background queue, one job at a time with the indexing. The café tables are created outside any transaction |
| [Public access rules created on a first boot can be missing from the cache until a restart](protected-pages-cache-misses-new-rules-on-17.md) (17 only) | umbraco/Umbraco-CMS | Not filed | Provisioning checks the cache after creating the rules and clears it if one is missing |
| [A first boot import that deletes the install's default language leaves every page a 404](usync-first-boot-import-deleting-default-language-breaks-routing.md) (17 only) | KevinJump/uSync | Not filed | The 17 uSync folder does not delete en-US |
| [Examine: a search with no field list finds nothing on a new site until a restart](examine-managed-query-finds-nothing-until-restart-on-a-new-site.md) (17 only) | Shazwazza/Examine | Not filed | The search passes the index's current field list |
