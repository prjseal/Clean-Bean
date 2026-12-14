// The public site: every page renders from Umbraco with its assets, the
// navigation, menu, gallery, map link, search and the 404 page.
const { test, expect } = require('@playwright/test');

const publicPages = [
  ['/', /sit down/i],
  ['/menu/', /menu/i],
  ['/gallery/', /gallery|room/i],
  ['/about/', /coffee/i],
  ['/contact/', /touch|contact/i],
  ['/privacy/', /privacy/i],
  ['/cookies/', /cookie/i],
  ['/terms/', /terms/i],
  ['/accessibility/', /accessib/i],
  ['/sections/', /./],
  ['/search/', /search/i],
  ['/log-in/', /log in/i],
  ['/register/', /account/i],
  ['/forgot-password/', /forgot password/i],
];

for (const [path, heading] of publicPages) {
  test(`${path} renders with its styles and scripts`, async ({ page }) => {
    const broken = [];
    page.on('response', (res) => {
      const url = new URL(res.url());
      if (url.origin === new URL(page.url() || 'http://x').origin && res.status() >= 400) broken.push(`${res.status()} ${url.pathname}`);
    });
    const res = await page.goto(path);
    expect(res.status()).toBe(200);
    await expect(page.locator('h1')).toHaveCount(1);
    await expect(page.locator('h1')).toContainText(heading);
    await expect(page).toHaveTitle(/Clean Bean/);
    // The generated CSS really loaded (an unstyled page still "renders").
    const ink = await page.evaluate(() => getComputedStyle(document.documentElement).getPropertyValue('--ink').trim());
    expect(ink).toBe('#17203f');
    expect(broken, 'same-origin requests that failed').toEqual([]);
  });
}

test('the member area is gated behind the login form', async ({ page }) => {
  for (const path of ['/dashboard/', '/messages/', '/your-usual/', '/place-order/', '/member-perks/']) {
    await page.goto(path);
    await expect(page.locator('#login-form'), path).toBeVisible();
  }
});

test('an unknown address gets the branded 404 page', async ({ page }) => {
  const res = await page.goto('/no-such-page-here/');
  expect(res.status()).toBe(404);
  await expect(page.locator('h1')).toContainText(/wandered off/i);
});

test('navigation: main menu, submenus and footer legal links', async ({ page }) => {
  await page.goto('/');
  const nav = page.locator('#primary-nav');
  for (const label of ['Menu', 'Gallery', 'About', 'Contact']) {
    await expect(nav.getByRole('link', { name: label, exact: true })).toBeVisible();
  }
  // Legal pages live in the footer, not the main menu.
  await expect(nav.getByRole('link', { name: 'Privacy' })).toHaveCount(0);
  const legal = page.getByRole('navigation', { name: 'Legal' });
  for (const label of ['Privacy', 'Cookies', 'Terms', 'Accessibility']) {
    await expect(legal.getByRole('link', { name: label })).toBeVisible();
  }
  // The Menu submenu opens and links to Food and Drinks.
  await nav.locator('.submenu-toggle').first().click();
  await expect(nav.getByRole('link', { name: 'Food' })).toBeVisible();
  await expect(nav.getByRole('link', { name: 'Drinks' })).toBeVisible();
});

test('UI text comes from the Dictionary', async ({ page }) => {
  await page.goto('/');
  await expect(page.locator('.skip-link')).toHaveText('Skip to main content');
  await expect(page.locator('#primary-nav').getByRole('link', { name: 'Log in' })).toBeVisible();
});

test('menu: 11 categories from the Library, with prices and dietary tags', async ({ page }) => {
  await page.goto('/menu/');
  await expect(page.locator('.menu-category')).toHaveCount(11);
  await expect(page.getByText('Flat White').first()).toBeVisible();
  expect(await page.locator('.menu-row__tag').count()).toBeGreaterThanOrEqual(15);
});

test('gallery: 12 photos open full size in the lightbox', async ({ page }) => {
  await page.goto('/gallery/');
  const photos = page.locator('#gallery a');
  await expect(photos).toHaveCount(12);
  await photos.first().scrollIntoViewIfNeeded();
  await page.waitForTimeout(500); // the lightbox script loads as the grid nears the viewport
  await photos.first().click();
  await expect(page.locator('.pswp')).toBeVisible();
  await page.keyboard.press('Escape');
});

test('contact page: address, opening hours and map link', async ({ page }) => {
  await page.goto('/contact/');
  await expect(page.getByText('8 Stoney Street').first()).toBeVisible();
  // The hours sit in the closing band under a visually hidden heading.
  await expect(page.locator('#opening-times-heading')).toHaveText('Opening times');
  await expect(page.locator('.contact-band .hours')).toContainText('Mon to Fri');
  await expect(page.getByRole('link', { name: 'View larger map' })).toHaveAttribute('href', /openstreetmap\.org/);
});

test('search: menu items and pages, with filters', async ({ page }) => {
  await page.goto('/search/?q=latte');
  await expect(page.locator('main')).toContainText(/results? for/i);
  await expect(page.locator('main').getByText(/latte/i).first()).toBeVisible();
  await page.goto('/search/?q=coffee&type=pages');
  await expect(page.locator('.search-filters [aria-current="true"]')).toContainText(/pages/i);
  // Pages marked noIndex (the member area, password pages) never show up.
  await page.goto('/search/?q=password');
  await expect(page.locator('main a[href*="forgot-password"], main a[href*="reset-password"]')).toHaveCount(0);
});

test('search: dietary labels, menu categories and accents', async ({ page }) => {
  const menuNames = () => page.locator('main .menu-row__name');
  // A dietary label is not part of an item's own text, but it finds the item.
  await page.goto('/search/?q=vegan');
  await expect(menuNames().filter({ hasText: 'Very Berry Pancakes' })).toHaveCount(1);
  // Vegan items are vegetarian too.
  await page.goto('/search/?q=vegetarian');
  await expect(menuNames().filter({ hasText: 'Very Berry Pancakes' })).toHaveCount(1);
  await expect(menuNames().filter({ hasText: 'Smashed Avocado' })).toHaveCount(1);
  // A category name finds the items listed under it.
  await page.goto('/search/?q=coffee');
  await expect(menuNames().filter({ hasText: 'Cappuccino' })).toHaveCount(1);
  // A category or label word narrows the other words rather than adding to them.
  await page.goto('/search/?q=iced%20coffee');
  await expect(menuNames().filter({ hasText: 'Iced Latte' })).toHaveCount(1);
  await expect(menuNames().filter({ hasText: 'Cappuccino' })).toHaveCount(0);
  // Accents are ignored, in pages and in menu items.
  await page.goto('/search/?q=cafe');
  await expect(page.locator('main .search-card__title').first()).toBeVisible();
  await page.goto('/search/?q=frappe');
  await expect(menuNames().filter({ hasText: 'Latte Frappé' })).toHaveCount(1);
});
