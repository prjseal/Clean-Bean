# Umbraco bugs found while building Clean Bean

Bugs in Umbraco CMS or its packages (Umbraco Search, uSync, the templates) that
turned up while working on this starter kit. Each has a file here with the
issue text ready to paste. They are written up here and not filed: Paul files
them.

| Bug | Target repository | Status | Workaround in Clean Bean |
|---|---|---|---|
| [A startup write on first boot waits 30 seconds, then fails with "database is locked"](sqlite-first-boot-write-waits-30s-then-fails.md) | umbraco/Umbraco-CMS | Not filed | From 19.0.0, start-up writes take the write lock before they read (`StartupDatabase.RunAsWriterAsync`) |
