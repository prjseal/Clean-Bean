// Setup: the starter kit ships no users, so the staff specs need one. This
// adds a user to the "Café staff" user group, which the kit creates on first
// boot, through the Management API as the administrator. Skipped when
// STAFF_USER names an existing login, or when there is no administrator login.
const { test, expect } = require('@playwright/test');
const { admin, staff, backofficeContext, logInBackoffice } = require('./helpers');

test('a Café staff user exists', async ({ browser }) => {
  test.skip(!staff.create, 'STAFF_USER was given: using that login');
  test.skip(!admin.user, 'No ADMIN_USER/ADMIN_PASSWORD to create the staff user with');

  const page = await (await browser.newContext(backofficeContext)).newPage();
  await logInBackoffice(page, admin);

  // The backoffice's own session cookie authorises these Management API calls.
  const api = (path, method = 'GET', body) => page.evaluate(async ([p, m, b]) => {
    const res = await fetch(p, {
      method: m,
      credentials: 'include',
      headers: b ? { 'Content-Type': 'application/json' } : undefined,
      body: b ? JSON.stringify(b) : undefined,
    });
    const text = await res.text();
    let json = null;
    try { json = text ? JSON.parse(text) : null; } catch { /* not JSON */ }
    return { status: res.status, body: json, text, created: res.headers.get('Umb-Generated-Resource') };
  }, [path, method, body]);

  const groups = await api('/umbraco/management/api/v1/user-group?skip=0&take=100');
  expect(groups.status).toBe(200);
  const group = groups.body.items.find((g) => g.alias === 'cafeStaff');
  expect(group, 'the "Café staff" user group the kit creates on first boot').toBeTruthy();

  const existing = await api(`/umbraco/management/api/v1/filter/user?filter=${encodeURIComponent(staff.user)}&take=10`);
  expect(existing.status).toBe(200);
  if (!existing.body.items.some((u) => u.email === staff.user)) {
    const created = await api('/umbraco/management/api/v1/user', 'POST', {
      email: staff.user,
      userName: staff.user,
      name: staff.name,
      userGroupIds: [{ id: group.id }],
      kind: 'Default',
    });
    expect(created.status, created.text).toBe(201);
    const id = created.created;
    expect(id, 'the new user id').toBeTruthy();

    const password = await api(`/umbraco/management/api/v1/user/${id}/change-password`, 'POST', { newPassword: staff.password });
    expect(password.status, password.text).toBe(200);
    const enabled = await api('/umbraco/management/api/v1/user/enable', 'POST', { userIds: [{ id }] });
    expect(enabled.status, enabled.text).toBe(200);
  }
  await page.context().close();
});
