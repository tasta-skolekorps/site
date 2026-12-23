import type { RouteObject } from 'react-router';
import { AppLayout } from './AppLayout';
import { adminRoutes } from './features/admin/routes';
import { authRoutes } from './features/auth/routes';
import { homeRoutes } from './features/home/routes';
import { memberRoutes } from './features/member/routes';
import { NotFoundPage } from './shared/components/NotFoundPage';
import { RouteError } from './shared/components/RouteError';

export const routes: RouteObject[] = [
  {
    path: '/',
    element: <AppLayout />,
    // Shown while the first lazy page loads.
    hydrateFallbackElement: <p>Laster…</p>,
    children: [
      {
        errorElement: <RouteError />,
        children: [
          ...homeRoutes,
          ...authRoutes,
          ...memberRoutes,
          ...adminRoutes,
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
];
