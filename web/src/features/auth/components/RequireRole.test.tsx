import { act, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { expect, test } from 'vitest';
import { fakeAuth, renderApp } from '../../../test/renderApp';
import { ApiError } from '../services/authService';

test('an anonymous visitor logs in and returns to the guarded page', async () => {
  const { router } = renderApp(fakeAuth(), '/medlem?side=2#topp');

  await userEvent.type(await screen.findByLabelText('Passord'), 'hemmelig');
  expect(router.state.location.pathname).toBe('/logg-inn');
  await userEvent.click(screen.getByRole('button', { name: 'Logg inn' }));

  await screen.findByRole('heading', { name: 'Medlemssider' });
  const { pathname, search, hash } = router.state.location;
  expect(pathname + search + hash).toBe('/medlem?side=2#topp');
});

test('a member cannot open an admin page', async () => {
  renderApp(fakeAuth('Member'), '/admin');

  expect(
    await screen.findByRole('heading', { name: 'Ingen tilgang' }),
  ).toBeInTheDocument();
  expect(
    screen.queryByRole('heading', { name: 'Administrasjon' }),
  ).not.toBeInTheDocument();
});

test('an admin can open member and admin pages', async () => {
  const { router } = renderApp(fakeAuth('Admin'), '/admin');
  await screen.findByRole('heading', { name: 'Administrasjon' });

  await act(() => router.navigate('/medlem'));

  expect(
    await screen.findByRole('heading', { name: 'Medlemssider' }),
  ).toBeInTheDocument();
});

test('an unknown role does not redirect to login', async () => {
  const auth = fakeAuth();
  auth.me.mockRejectedValue(new ApiError('unavailable'));
  const { router } = renderApp(auth, '/medlem');

  expect(
    await screen.findByText('Siden kan ikke vises nå.'),
  ).toBeInTheDocument();
  expect(router.state.location.pathname).toBe('/medlem');
});
