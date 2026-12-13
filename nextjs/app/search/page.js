import Link from 'next/link';
import ApiDown from '@/components/ApiDown';
import { formatPrice, getDictionary, getSearchResults } from '@/lib/umbraco';

export const metadata = { title: 'Search' };

function first(value) {
  return Array.isArray(value) ? value[0] : value;
}

export default async function SearchPage({ searchParams }) {
  const params = await searchParams;
  const q = (first(params.q) ?? '').trim();
  const page = Math.max(1, Number.parseInt(first(params.page) ?? '1', 10) || 1);

  const [dictionary, results] = await Promise.all([getDictionary(), q ? getSearchResults(q, page) : null]);
  const { t } = dictionary;
  const down = results ? !results.ok : dictionary.down;

  const menuItems = results?.data?.menuItems ?? [];
  const pages = results?.data?.pages ?? [];
  const pageCount = results?.data?.pageCount ?? 0;
  const currentPage = results?.data?.page ?? page;
  const pageHref = (number) => '/search?' + new URLSearchParams({ q, page: String(number) });

  return (
    <>
      <h1 data-testid="page-title">{t('Search.Action', 'Search')}</h1>

      <form className="search-form" action="/search" method="get" role="search" data-testid="search-form">
        <label htmlFor="q">{t('Search.Label', 'Search the menu and pages')}</label>
        <div className="search-form__row">
          <input
            id="q"
            name="q"
            type="search"
            defaultValue={q}
            placeholder={t('Search.Placeholder', 'Try “sourdough” or “opening times”')}
            data-testid="search-input"
          />
          <button type="submit" className="button" data-testid="search-submit">
            {t('Search.Action', 'Search')}
          </button>
        </div>
      </form>

      {down && <ApiDown />}

      {results?.ok && menuItems.length === 0 && pages.length === 0 && (
        <p className="notice" data-testid="search-no-results">
          {t('Search.NoResults', 'No results for “{0}”.').replace('{0}', q)}
        </p>
      )}

      {menuItems.length > 0 && (
        <section data-testid="search-menu-items">
          <h2 className="section-label">On the menu</h2>
          <ul className="menu-rows">
            {menuItems.map((item) => (
              <li key={item.id} className="menu-row" data-testid="search-result" data-result-type="menu-item">
                <span className="menu-row__name-group">
                  <Link className="menu-row__name" href={'/menu#' + item.anchorId} data-testid="search-result-name">
                    {item.name}
                  </Link>
                  <span className="menu-row__meta">
                    {item.group}, {item.category}
                  </span>
                </span>
                <span className="menu-row__price">{formatPrice(item.price)}</span>
              </li>
            ))}
          </ul>
        </section>
      )}

      {pages.length > 0 && (
        <section data-testid="search-pages">
          <h2 className="section-label">Pages</h2>
          <ul className="page-results">
            {pages.map((result) => (
              <li key={result.id} className="page-result" data-testid="search-result" data-result-type="page">
                <h3 data-testid="search-result-name">{result.title || result.name}</h3>
                {result.description && <p>{result.description}</p>}
                {result.url && (
                  <p className="page-result__url" data-testid="search-result-url">
                    {result.url}
                  </p>
                )}
              </li>
            ))}
          </ul>
          {pageCount > 1 && (
            <nav className="pager" aria-label="Pages of results" data-testid="search-pager">
              {currentPage > 1 && (
                <Link href={pageHref(currentPage - 1)} data-testid="search-previous">
                  Previous
                </Link>
              )}
              <span>
                Page {currentPage} of {pageCount}
              </span>
              {currentPage < pageCount && (
                <Link href={pageHref(currentPage + 1)} data-testid="search-next">
                  Next
                </Link>
              )}
            </nav>
          )}
        </section>
      )}
    </>
  );
}
