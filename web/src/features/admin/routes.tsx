import type { RouteObject } from 'react-router';
import { RequireRole } from '../auth/components/RequireRole';

export const adminRoutes: RouteObject[] = [
  {
    path: 'admin',
    element: <RequireRole role="Admin" />,
    children: [
      {
        index: true,
        lazy: async () => ({
          Component: (await import('./AdminPage')).default,
        }),
      },
    ],
  },
];
