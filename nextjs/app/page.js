import Link from 'next/link';
import ApiDown from '@/components/ApiDown';
import { getDictionary } from '@/lib/umbraco';

export default async function HomePage() {
  const { down, t } = await getDictionary();

  return (
    <>
      <p className="section-label">Headless demo</p>
      <h1 data-testid="page-title">Clean Bean, served by Next.js</h1>
      <p className="lede">
        This small site shows the Clean Bean starter kit working headless. Umbraco holds the content. This
        site reads it through the kit&apos;s JSON API and is told to refresh when an editor publishes.
      </p>

      {down && <ApiDown />}

      <ul className="cards" data-testid="home-links">
        <li className="card">
          <h2>
            <Link href="/menu" data-testid="home-link-menu">
              {t('Navigation.Menu', 'Menu')}
            </Link>
          </h2>
          <p>Food and drinks from the menu endpoint, cached until Umbraco says the menu changed.</p>
        </li>
        <li className="card">
          <h2>
            <Link href="/search" data-testid="home-link-search">
              {t('Search.Action', 'Search')}
            </Link>
          </h2>
          <p>The same search as the Umbraco site, over menu items and pages.</p>
        </li>
        <li className="card">
          <h2>
            <Link href="/contact" data-testid="home-link-contact">
              Contact
            </Link>
          </h2>
          <p>A form that posts to the contact endpoint and shows what the API says is wrong.</p>
        </li>
      </ul>
    </>
  );
}
