import { expect, type Page } from '@playwright/test';

export const heading = (page: Page, name: string) =>
  page.getByRole('heading', { level: 1, name, exact: true });

export const menu = (page: Page) =>
  page.getByRole('navigation', { name: 'Hovedmeny' });

export const menus = {
  anonymous: ['Hjem', 'Logg inn'],
  member: ['Hjem', 'Medlemssider', 'Logg ut'],
  admin: ['Hjem', 'Medlemssider', 'Administrasjon', 'Logg ut'],
};

export async function expectMenu(page: Page, items: string[]) {
  await expect(menu(page).getByRole('listitem')).toHaveText(items);
}

export async function logIn(page: Page, password: string) {
  await page.getByLabel('Passord').fill(password);
  await page
    .getByRole('main')
    .getByRole('button', { name: 'Logg inn' })
    .click();
}

export async function expectNoHorizontalScroll(page: Page) {
  const overflow = await page.evaluate(
    () =>
      document.documentElement.scrollWidth -
      document.documentElement.clientWidth,
  );
  expect(overflow).toBeLessThanOrEqual(0);
}
