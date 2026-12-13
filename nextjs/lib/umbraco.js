// Every call to the Clean Bean headless API goes through this file. It only
// runs on the Next.js server, so the browser never sees the Umbraco address.
import 'server-only';

export const CACHE_TAGS = {
  menu: 'menu',
  dictionary: 'dictionary',
};

// How long a cached answer is kept when no revalidation message arrives.
const FALLBACK_REVALIDATE_SECONDS = 3600;
const TIMEOUT_MILLISECONDS = 5000;

export function umbracoUrl() {
  return (process.env.UMBRACO_URL || 'http://localhost:39191').replace(/\/+$/, '');
}

/**
 * Calls the API and never throws.
 * Returns { ok, status, data, down }. "down" is true when the Umbraco site
 * did not answer at all, or answered with a server error.
 */
async function call(path, init = {}) {
  let response;
  try {
    response = await fetch(umbracoUrl() + path, {
      ...init,
      headers: { Accept: 'application/json', ...init.headers },
      signal: AbortSignal.timeout(TIMEOUT_MILLISECONDS),
    });
  } catch {
    return { ok: false, status: 0, data: null, down: true };
  }

  let data = null;
  try {
    data = await response.json();
  } catch {
    // Not JSON (an empty 404 or 429, or an HTML error page). Leave it null.
  }

  return {
    ok: response.ok,
    status: response.status,
    data,
    down: response.status >= 500,
  };
}

/** GET /api/v1/menu/getMenu. Cached under the "menu" tag. */
export function getMenu() {
  return call('/api/v1/menu/getMenu', {
    next: { tags: [CACHE_TAGS.menu], revalidate: FALLBACK_REVALIDATE_SECONDS },
  });
}

/** GET /api/v1/search/getSearchResults. Never cached. */
export function getSearchResults(searchQuery, page = 1) {
  const query = new URLSearchParams({ searchQuery, page: String(page) });
  return call('/api/v1/search/getSearchResults?' + query, { cache: 'no-store' });
}

/** POST /api/v1/contact/postContactForm. */
export function postContactForm({ name, email, message }) {
  return call('/api/v1/contact/postContactForm', {
    method: 'POST',
    cache: 'no-store',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ name, email, message }),
  });
}

/**
 * GET /api/v1/dictionary/getDictionaryTranslations. Cached under the
 * "dictionary" tag. Returns { down, t } where t(key, fallback) gives the
 * dictionary value, or the fallback when the API has nothing for that key.
 */
export async function getDictionary() {
  const result = await call('/api/v1/dictionary/getDictionaryTranslations', {
    next: { tags: [CACHE_TAGS.dictionary], revalidate: FALLBACK_REVALIDATE_SECONDS },
  });

  const values = new Map();
  if (result.ok && Array.isArray(result.data)) {
    for (const item of result.data) {
      // The API sends the key back as the value when there is no translation.
      if (item?.key && item.value && item.value !== item.key) {
        values.set(item.key, item.value);
      }
    }
  }

  return {
    down: !result.ok,
    t: (key, fallback) => values.get(key) ?? fallback,
  };
}

const priceFormat = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' });

export function formatPrice(price) {
  return typeof price === 'number' ? priceFormat.format(price) : '';
}
