import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { expect, test } from 'vitest';
import { ApiError } from './features/auth/services/authService';
import { fakeAuth, renderApp } from './test/renderApp';

function menu() {
  const nav = screen.getByRole('navigation', { name: 'Hovedmeny' });
  return within(nav)
    .getAllByRole('listitem')
    .map((item) => item.textContent);
}

test.each([
  ['Anonymous', ['Hjem', 'Logg inn']],
  ['Member', ['Hjem', 'Medlemssider', 'Logg ut']],
  ['Admin', ['Hjem', 'Medlemssider', 'Administrasjon', 'Logg ut']],
] as const)('menu for %s', async (role, items) => {
  renderApp(fakeAuth(role));

  await screen.findByRole('heading', { name: 'Tasta skolekorps' });
  await expect.poll(menu).toEqual(items);
});

test('public content renders and an error is shown when the API is unavailable', async () => {
  const auth = fakeAuth();
  auth.me.mockRejectedValueOnce(new ApiError('unavailable'));
  renderApp(auth);

  expect(await screen.findByRole('alert')).toHaveTextContent(
    'Vi får ikke kontakt med serveren',
  );
  expect(
    await screen.findByRole('heading', { name: 'Tasta skolekorps' }),
  ).toBeInTheDocument();

  await userEvent.click(screen.getByRole('button', { name: 'Prøv igjen' }));
  await expect.poll(() => screen.queryByRole('alert')).toBeNull();
});

test('logging out from a guarded page ends on the front page', async () => {
  const auth = fakeAuth('Member');
  const { router } = renderApp(auth, '/medlem');
  await screen.findByRole('heading', { name: 'Medlemssider' });

  await userEvent.click(screen.getByRole('button', { name: 'Logg ut' }));

  await screen.findByRole('link', { name: 'Logg inn' });
  expect(auth.logout).toHaveBeenCalledOnce();
  expect(router.state.location.pathname).toBe('/');
});

test('a failed logout keeps the user logged in and says so', async () => {
  const auth = fakeAuth('Member');
  auth.logout.mockRejectedValue(new ApiError('unavailable'));
  renderApp(auth);

  await userEvent.click(await screen.findByRole('button', { name: 'Logg ut' }));

  expect(await screen.findByRole('alert')).toHaveTextContent(
    'Du ble ikke logget ut',
  );
  expect(screen.getByRole('button', { name: 'Logg ut' })).toBeInTheDocument();
});

test('unknown addresses show the 404 page', async () => {
  renderApp(fakeAuth(), '/finnes-ikke');

  expect(
    await screen.findByRole('heading', { name: 'Siden finnes ikke' }),
  ).toBeInTheDocument();
});
