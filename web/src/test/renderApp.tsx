import { render } from '@testing-library/react';
import { createMemoryRouter } from 'react-router';
import { vi } from 'vitest';
import App from '../App';
import { createQueryClient } from '../createQueryClient';
import type { AuthService, Role } from '../features/auth/services/authService';
import { routes } from '../routes';

export function fakeAuth(role: Role = 'Anonymous') {
  return {
    me: vi.fn<AuthService['me']>().mockResolvedValue({ role }),
    login: vi.fn<AuthService['login']>().mockResolvedValue({ role: 'Member' }),
    logout: vi.fn<AuthService['logout']>().mockResolvedValue(),
  };
}

export function renderApp(auth: AuthService, path = '/') {
  const queryClient = createQueryClient();
  queryClient.setDefaultOptions({ queries: { retry: false } });
  const router = createMemoryRouter(routes, { initialEntries: [path] });

  render(<App services={{ auth }} queryClient={queryClient} router={router} />);
  return { router };
}
