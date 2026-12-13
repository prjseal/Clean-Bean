# Where the port came from

The site was ported from `prjseal/umbraco-18-tutorial` by
`tools/port-from-tutorial.sh` on 2026-12-13.

- Source commit: `3b2ec21a742bb6158d09035c95779ae6a794277f`
- Source folders: `src/CleanBean.Site` (Umbraco 19.0.0, net11.0, uSync 19.0.0),
  `00-html-css-js/css`, `js`, `fonts` and `favicon.svg`,
  `tutorial/acceptance/tests` and `tools/mail-sink.js`

Left behind on purpose (plan section 4, item 7): `Program.cs` and the
`appsettings*.json` files (rewritten here), `Hosting/StaleBinaryCleanup.cs`,
`Composing/SingleServerComposer.cs`, `appsettings.Production.json`, the
UmbHost deploy workflow, and every real address, login and secret.
