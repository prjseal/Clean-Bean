// Tidy up: delete this run's test member from the backoffice. Deleting a
// member also deletes their orders and messages (what the privacy policy
// promises when someone closes their account), so this checks that too.
// Needs a login with the Members section; skipped without one.
const { test, expect } = require('@playwright/test');
const { admin, backofficeContext, loadState, logInBackoffice } = require('./helpers');

test('deleting the test member removes them and their orders and messages', async ({ browser }) => {
  test.skip(!admin.user, 'No ADMIN_USER/ADMIN_PASSWORD: the test member is left in place');
  const { email } = loadState();
  test.skip(!email, 'The member journey did not register anyone this run');

  const page = await (await browser.newContext(backofficeContext)).newPage();
  await logInBackoffice(page, admin);

  // The backoffice's own session cookie authorises these Management API calls.
  const api = (path, method = 'GET') => page.evaluate(async ([p, m]) => {
    const res = await fetch(p, { method: m, credentials: 'include' });
    const text = await res.text();
    return { status: res.status, body: text ? JSON.parse(text) : null };
  }, [path, method]);

  const found = await api(`/umbraco/management/api/v1/filter/member?filter=${encodeURIComponent(email)}&take=10`);
  expect(found.status).toBe(200);
  const memberRow = found.body.items.find((m) => m.email === email);
  expect(memberRow, `member ${email}`).toBeTruthy();

  const before = await api('/umbraco/cafe-inbox/api/v1/orders?take=200');
  expect(before.body.some((o) => o.memberEmail === email)).toBe(true);

  expect((await api(`/umbraco/management/api/v1/member/${memberRow.id}`, 'DELETE')).status).toBe(200);

  const after = await api('/umbraco/cafe-inbox/api/v1/orders?take=200');
  expect(after.body.some((o) => o.memberEmail === email)).toBe(false);
  const threads = await api('/umbraco/cafe-inbox/api/v1/threads');
  expect(threads.body.some((t) => t.memberKey === memberRow.id)).toBe(false);
  await page.context().close();
});
