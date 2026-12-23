import type { RouteObject } from 'react-router';
import { RequireRole } from '../auth/components/RequireRole';

export const memberRoutes: RouteObject[] = [
  {
    path: 'medlem',
    element: <RequireRole role="Member" />,
    children: [
      {
        index: true,
        lazy: async () => ({
          Component: (await import('./MemberPage')).default,
        }),
      },
    ],
  },
];
