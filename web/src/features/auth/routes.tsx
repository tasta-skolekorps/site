import type { RouteObject } from 'react-router';

export const authRoutes: RouteObject[] = [
  {
    path: 'logg-inn',
    lazy: async () => ({
      Component: (await import('./components/LoginPage')).default,
    }),
  },
];
