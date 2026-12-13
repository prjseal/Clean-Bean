import Link from 'next/link';
import { getDictionary } from '@/lib/umbraco';
import './globals.css';

export const metadata = {
  title: { default: 'Clean Bean headless demo', template: '%s | Clean Bean headless demo' },
  description: 'A small Next.js site that reads the Clean Bean starter kit through its headless API.',
};

// Nothing is fetched while the site builds. Every page is rendered when it is
// asked for, and the API answers are cached by tag (see lib/umbraco.js).
export const dynamic = 'force-dynamic';

export default async function RootLayout({ children }) {
  const { t } = await getDictionary();

  return (
    <html lang="en-GB">
      <body>
        <a className="skip-link" href="#main">
          {t('General.SkipToContent', 'Skip to main content')}
        </a>
        <header className="site-header">
          <Link className="site-header__brand" href="/" data-testid="site-brand">
            Clean Bean
          </Link>
          <nav aria-label="Main" data-testid="site-nav">
            <ul className="site-nav">
              <li>
                <Link href="/menu" data-testid="nav-menu">
                  {t('Navigation.Menu', 'Menu')}
                </Link>
              </li>
              <li>
                <Link href="/search" data-testid="nav-search">
                  {t('Search.Action', 'Search')}
                </Link>
              </li>
              <li>
                <Link href="/contact" data-testid="nav-contact">
                  Contact
                </Link>
              </li>
            </ul>
          </nav>
        </header>
        <main id="main" className="main">
          {children}
        </main>
        <footer className="site-footer">
          <p>Clean Bean headless demo. Content comes from Umbraco through the Café headless API.</p>
        </footer>
      </body>
    </html>
  );
}
