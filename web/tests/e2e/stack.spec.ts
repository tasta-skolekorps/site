import { expect, test, type Page } from '@playwright/test';
import { apiUrl, memberPassword } from './stack.ts';

// Called from the page, so the browser applies its own CORS and cookie rules.
// Playwright's request fixture sends Secure cookies where a browser would not.
function callApi(page: Page, path: string, body?: object) {
  return page.evaluate(
    async ({ url, body }) => {
      const response = await fetch(url, {
        credentials: 'include',
        ...(body && {
          method: 'POST',
          headers: {
            'Content-Type': 'application/json',
            'X-Requested-With': 'tsk-site',
          },
          body: JSON.stringify(body),
        }),
      });
      return { status: response.status, body: await response.json() };
    },
    { url: `${apiUrl}${path}`, body },
  );
}

test('front page loads', async ({ page }) => {
  await page.goto('/');

  await expect(
    page.getByRole('heading', { level: 1, name: 'Deliberate failure' }),
  ).toBeVisible();
});

test('login cookie is kept and sent cross-origin', async ({ page }) => {
  await page.goto('/');

  const login = await callApi(page, '/api/auth/login', {
    password: memberPassword,
  });
  expect(login).toEqual({ status: 200, body: { role: 'Member' } });

  await page.reload();
  const me = await callApi(page, '/api/auth/me');
  expect(me).toEqual({ status: 200, body: { role: 'Member' } });
});
