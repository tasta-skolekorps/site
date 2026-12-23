// The API allows 10 login requests a minute from one IP, and every test shares it.
// A run sends 8: three here and one in stack.spec.ts, in each of the two browsers.
// Add assertions to an existing journey rather than another real login.
import { expect, test, type Locator, type Page } from '@playwright/test';
import { expectNoSeriousViolations } from './pages/axe.ts';
import {
  expectMenu,
  expectNoHorizontalScroll,
  heading,
  logIn,
  menu,
  menus,
} from './pages/shell.ts';
import { adminPassword, apiUrl, memberPassword, webUrl } from './stack.ts';

async function tabTo(page: Page, browserName: string, target: Locator) {
  const webkit = browserName === 'webkit';
  // The Windows build of WebKit cannot tab to links at all. Linux (CI) checks the order.
  if (
    webkit &&
    process.platform === 'win32' &&
    (await target.evaluate((element) => element.tagName === 'A'))
  ) {
    await target.focus();
    return;
  }
  // As in Safari, WebKit on macOS needs Alt to include links.
  const key = webkit && process.platform === 'darwin' ? 'Alt+Tab' : 'Tab';
  await expect(async () => {
    await page.keyboard.press(key);
    await expect(target).toBeFocused({ timeout: 100 });
  }).toPass({ intervals: [0], timeout: 5_000 });
}

test('member uses the site with the keyboard only', async ({
  page,
  browserName,
}) => {
  await page.goto('/');
  await expectMenu(page, menus.anonymous);
  await tabTo(
    page,
    browserName,
    page.getByRole('link', { name: 'Hopp til innholdet' }),
  );
  await page.keyboard.press('Enter');
  await expect(page.getByRole('main')).toBeFocused();

  await page.goto('/');
  await expectMenu(page, menus.anonymous);
  await tabTo(
    page,
    browserName,
    menu(page).getByRole('link', { name: 'Logg inn' }),
  );
  await page.keyboard.press('Enter');
  await expect(heading(page, 'Logg inn')).toBeVisible();

  await page.goto('/medlem');
  await expect(page).toHaveURL('/logg-inn');
  await expect(heading(page, 'Logg inn')).toBeVisible();
  await tabTo(page, browserName, page.getByLabel('Passord'));
  await page.keyboard.type(memberPassword);
  await page.keyboard.press('Enter');

  await expect(page).toHaveURL('/medlem');
  await expect(heading(page, 'Medlemssider')).toBeVisible();
  await expectMenu(page, menus.member);

  await page.reload();
  await expect(heading(page, 'Medlemssider')).toBeVisible();

  await page.goto('/admin');
  await expect(heading(page, 'Ingen tilgang')).toBeVisible();
  await expectMenu(page, menus.member);

  await tabTo(
    page,
    browserName,
    menu(page).getByRole('button', { name: 'Logg ut' }),
  );
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL('/');
  await expectMenu(page, menus.anonymous);
});

test('admin logs in from a direct link, stays logged in and logs out', async ({
  page,
}) => {
  await page.goto('/admin');
  await expect(page).toHaveURL('/logg-inn');
  await logIn(page, adminPassword);

  await expect(page).toHaveURL('/admin');
  await expect(heading(page, 'Administrasjon')).toBeVisible();
  await expectMenu(page, menus.admin);

  await page.reload();
  await expect(heading(page, 'Administrasjon')).toBeVisible();

  await page.setViewportSize({ width: 360, height: 740 });
  await expectMenu(page, menus.admin);
  await expectNoHorizontalScroll(page);

  await menu(page).getByRole('button', { name: 'Logg ut' }).click();
  await expect(page).toHaveURL('/');
  await expectMenu(page, menus.anonymous);

  // The cookie is gone, not only the state in the page.
  await page.goto('/admin');
  await expect(page).toHaveURL('/logg-inn');
  await expectMenu(page, menus.anonymous);
});

test('logout from a guarded page ends on the front page', async ({ page }) => {
  // Stubbed: opening the page directly makes sure the front page is not loaded yet.
  const headers = {
    'Access-Control-Allow-Origin': webUrl,
    'Access-Control-Allow-Credentials': 'true',
  };
  await page.route(`${apiUrl}/api/auth/me`, (route) =>
    route.fulfill({ headers, json: { role: 'Admin' } }),
  );
  await page.route(`${apiUrl}/api/auth/logout`, (route) =>
    route.fulfill({ status: 204, headers }),
  );
  await page.goto('/admin');
  await menu(page).getByRole('button', { name: 'Logg ut' }).click();

  await expectMenu(page, menus.anonymous);
  await expect(heading(page, 'Tasta skolekorps')).toBeVisible();
  await expect(page).toHaveURL('/');
});

test('wrong password shows an accessible message', async ({ page }) => {
  await page.goto('/logg-inn');
  await logIn(page, 'not-the-password');

  await expect(page.getByRole('alert')).toHaveText('Feil passord. Prøv igjen.');
  await expect(page.getByLabel('Passord')).toBeFocused();
  await expect(page).toHaveURL('/logg-inn');
  await expectNoSeriousViolations(page);
});

test('too many attempts shows a message', async ({ page }) => {
  // Stubbed, so the real limit is not used up for the other tests.
  await page.route(`${apiUrl}/api/auth/login`, (route) =>
    route.fulfill({
      status: 429,
      contentType: 'application/problem+json',
      headers: {
        'Access-Control-Allow-Origin': webUrl,
        'Access-Control-Allow-Credentials': 'true',
      },
      body: JSON.stringify({ status: 429, code: 'too_many_attempts' }),
    }),
  );
  await page.goto('/logg-inn');
  await logIn(page, 'not-the-password');

  await expect(page.getByRole('alert')).toHaveText(
    'For mange innloggingsforsøk. Vent et minutt og prøv igjen.',
  );
});
