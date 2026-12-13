# Examine: a search with no field list finds nothing on a new site until a restart

**Target repository:** Shazwazza/Examine
**Seen on:** Umbraco 17.5.1 (the Examine version it ships), SQLite
**Status:** not filed. Seen on 17.5.1. The kit now targets 17.8.3, and the fault has not been retested there without the workaround, so check it still happens before filing

## What happens

A site searches the External index with `ManagedQuery(term)`, giving no fields,
so that every field is searched. On a new site whose content arrives during the
first start, that search returns nothing for any term, for as long as the site
runs. Restart the site and the same search finds what it should.

The index is not empty. On a site in this state the backoffice shows the
External index as healthy with 100 documents and 62 fields, a search naming a
field (`nodeName:latte`) returns 6 results, and a search for `latte` with no
field returns none.

Rebuilding the index does not help.

## What it looks like

The searcher works out the list of all fields once and keeps it. If the first
search (or the first use of the searcher) comes before any content is indexed,
the list it keeps has no content fields in it, and a search of "all fields"
searches none of them.

## To reproduce

1. A new Umbraco 17.5.1 site whose content is imported on first boot.
2. Search the External index with `CreateQuery("content").ManagedQuery("a word in a node name")`
   as soon as the site answers.
3. No results, now or later. Restart: results.

## Expected

A search of all fields uses the fields the index has at the time of the search.

## Workaround in Clean Bean

`SiteSearchService` on the 17 branch reads the field names from the index
(`IIndexStats.GetFieldNames()`) on every search and passes them to
`ManagedQuery(term, fields)`.
