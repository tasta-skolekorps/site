import { QueryClientProvider } from '@tanstack/react-query';
import { act, renderHook, waitFor } from '@testing-library/react';
import type { ReactNode } from 'react';
import { expect, test } from 'vitest';
import { createQueryClient } from '../../../createQueryClient';
import { ServicesProvider } from '../../../shared/di/ServicesProvider';
import { fakeAuth } from '../../../test/renderApp';
import type { Session } from '../services/authService';
import { useLogin, useSession } from './useSession';

function renderSession(auth: ReturnType<typeof fakeAuth>) {
  const queryClient = createQueryClient();
  return renderHook(() => ({ session: useSession(), login: useLogin() }), {
    wrapper: ({ children }: { children: ReactNode }) => (
      <ServicesProvider services={{ auth }}>
        <QueryClientProvider client={queryClient}>
          {children}
        </QueryClientProvider>
      </ServicesProvider>
    ),
  });
}

test('the role is unknown until the API has answered', async () => {
  const { result } = renderSession(fakeAuth('Admin'));

  expect(result.current.session.role).toBeUndefined();
  await waitFor(() => expect(result.current.session.role).toBe('Admin'));
});

test('a late me answer does not overwrite a login', async () => {
  const auth = fakeAuth();
  let answerMe!: (session: Session) => void;
  auth.me.mockReturnValue(new Promise((resolve) => (answerMe = resolve)));
  const { result } = renderSession(auth);

  await act(() => result.current.login.mutateAsync('hemmelig'));
  await act(async () => answerMe({ role: 'Anonymous' }));

  await waitFor(() => expect(result.current.session.role).toBe('Member'));
});
