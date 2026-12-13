// The headless side: the Next.js site in nextjs/ reads the kit's API, and the
// Umbraco site tells it when content changes. Skipped unless NEXTJS_URL is
// set. tools/test-nextjs.sh starts both sites and runs this file.
const { test, expect } = require('@playwright/test');
const { backofficeContext, backofficeApi, admin, mailApi, runId, waitForMail, logInBackoffice, openPage, closePage, snap } = require('./helpers');

const nextUrl = (process.env.NEXTJS_URL || '').replace(/\/$/, '');
test.skip(!nextUrl, 'NEXTJS_URL is not set');

// The Espresso menu item. Its key is the same on every install.
const espresso = '28db2b68-d135-46bb-81d1-1f4b402265f5';
const id = (name) => `[data-testid="${name}"]`;

test('the home page links to the menu, the search and the contact form', async ({ page }) => {
  await page.goto(`${nextUrl}/`);
  await expect(page.locator(id('api-down'))).toHaveCount(0);
  for (const link of ['home-link-menu', 'home-link-search', 'home-link-contact']) {
    await expect(page.locator(id(link))).toBeVisible();
  }
});

test('the menu comes from the API: categories, items, prices', async ({ page }) => {
  await page.goto(`${nextUrl}/menu`);
  await expect(page.locator(id('menu-category')).first()).toBeVisible();
  expect(await page.locator(id('menu-item')).count()).toBeGreaterThan(50);
  const row = page.locator(id('menu-item')).filter({ has: page.locator(id('menu-item-name'), { hasText: /^Espresso$/ }) }).first();
  await expect(row.locator(id('menu-item-price'))).toHaveText(/\d+\.\d{2}/);
});

test('the search finds menu items and pages', async ({ page }) => {
  await page.goto(`${nextUrl}/search`);
  await page.fill(id('search-input'), 'latte');
  await page.click(id('search-submit'));
  await expect(page.locator(`${id('search-result')}[data-result-type="menu-item"]`).first()).toBeVisible();
  await expect(page.locator(id('search-menu-items'))).toContainText('Latte');

  // One made up word: a real word, even with a suffix, matches on Umbraco 19.
  await page.fill(id('search-input'), `zqxjv${runId}`);
  await page.click(id('search-submit'));
  await expect(page.locator(id('search-no-results'))).toBeVisible();
});

test('the contact form shows the API\'s validation messages, then sends', async ({ page }) => {
  await page.goto(`${nextUrl}/contact`);
  // Past the browser's own checks, so the API does the validating.
  await page.locator(id('contact-form')).evaluate((form) => { form.noValidate = true; });
  await page.click(id('contact-submit'));
  await expect(page.locator(id('contact-field-error')).first()).toBeVisible();

  const subject = `Headless ${runId}`;
  await page.fill(id('contact-name'), 'Headless Visitor');
  await page.fill(id('contact-email'), `headless+${runId}@example.com`);
  await page.fill(id('contact-message'), `${subject}: do you take bookings?`);
  await page.click(id('contact-submit'));
  await expect(page.locator(id('contact-success'))).toBeVisible();

  if (mailApi) {
    const mail = await waitForMail(new RegExp(subject));
    expect(mail.body).toContain('do you take bookings?');
  }
});

test('a price changed in the backoffice reaches the Next.js menu', async ({ page, browser }) => {
  test.skip(!admin.user, 'No ADMIN_USER/ADMIN_PASSWORD to change a price with');

  const priceOf = async () => {
    await page.goto(`${nextUrl}/menu`);
    const row = page.locator(id('menu-item')).filter({ has: page.locator(id('menu-item-name'), { hasText: /^Espresso$/ }) }).first();
    return (await row.locator(id('menu-item-price')).innerText()).trim();
  };
  const before = await priceOf();

  const backoffice = await openPage(browser, '06-admin-changes-a-price', backofficeContext);
  await logInBackoffice(backoffice, admin);
  const api = backofficeApi(backoffice);

  // A menu item is a Library element on Umbraco 19 and a content node on 17.
  const probe = await api(`/umbraco/management/api/v1/element/${espresso}`);
  const kind = probe.status === 200 ? 'element' : 'document';
  const item = `/umbraco/management/api/v1/${kind}/${espresso}`;

  const setPrice = async (price) => {
    const current = await api(item);
    expect(current.status, current.text).toBe(200);
    const saved = await api(item, 'PUT', {
      ...(kind === 'document' ? { template: current.body.template } : {}),
      values: current.body.values.map((v) => ({ alias: v.alias, culture: v.culture ?? null, segment: v.segment ?? null, value: v.alias === 'price' ? price : v.value })),
      variants: current.body.variants.map((v) => ({ culture: v.culture ?? null, segment: v.segment ?? null, name: v.name })),
    });
    expect(saved.status, saved.text).toBe(200);
    const published = await api(`${item}/publish`, 'PUT', { publishSchedules: [{ culture: null }] });
    expect(published.status, published.text).toBe(200);
    return current.body.values.find((v) => v.alias === 'price')?.value;
  };

  const original = await setPrice(9.99);
  try {
    // The menu is cached by Next.js, so only the hook can make this appear.
    await expect.poll(priceOf, { timeout: 20_000 }).toContain('9.99');
    await snap(page, 'Next.js menu with the new Espresso price');
  } finally {
    await setPrice(original);
    await closePage(backoffice);
  }
  await expect.poll(priceOf, { timeout: 20_000 }).toBe(before);
});
