import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { expect, test } from 'vitest';
import { fakeAuth, renderApp } from '../../../test/renderApp';
import { ApiError } from '../services/authService';

test.each([
  ['wrong_password', 'Feil passord'],
  ['too_many_attempts', 'For mange innloggingsforsøk'],
  ['unavailable', 'Vi får ikke kontakt med serveren'],
  ['some_new_code', 'Innloggingen mislyktes'],
])('shows the message for %s', async (code, message) => {
  const auth = fakeAuth();
  auth.login.mockRejectedValue(new ApiError(code));
  renderApp(auth, '/logg-inn');

  const input = await screen.findByLabelText('Passord');
  await userEvent.type(input, 'feil{Enter}');

  expect(await screen.findByRole('alert')).toHaveTextContent(message);
  expect(input).toHaveAccessibleDescription(expect.stringContaining(message));
  expect(input).toHaveFocus();
});

test('an empty password is not sent', async () => {
  const auth = fakeAuth();
  renderApp(auth, '/logg-inn');

  await userEvent.click(
    await screen.findByRole('button', { name: 'Logg inn' }),
  );

  expect(screen.getByRole('alert')).toHaveTextContent('Skriv inn et passord.');
  expect(auth.login).not.toHaveBeenCalled();
});

test('logging in shows the front page and the member menu', async () => {
  const auth = fakeAuth();
  const { router } = renderApp(auth, '/logg-inn');

  await userEvent.type(
    await screen.findByLabelText('Passord'),
    'hemmelig{Enter}',
  );

  expect(
    await screen.findByRole('link', { name: 'Medlemssider' }),
  ).toBeInTheDocument();
  expect(auth.login).toHaveBeenCalledWith('hemmelig');
  expect(router.state.location.pathname).toBe('/');
});
