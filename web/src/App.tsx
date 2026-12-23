import { QueryClientProvider, type QueryClient } from '@tanstack/react-query';
import type { createBrowserRouter } from 'react-router';
import { RouterProvider } from 'react-router/dom';
import { ServicesProvider } from './shared/di/ServicesProvider';
import type { Services } from './shared/services/createServices';

export default function App({
  services,
  queryClient,
  router,
}: {
  services: Services;
  queryClient: QueryClient;
  router: ReturnType<typeof createBrowserRouter>;
}) {
  return (
    <ServicesProvider services={services}>
      <QueryClientProvider client={queryClient}>
        {/* Without transitions, or the session can change before a navigation has rendered and
            the guard of the page being left redirects to login, as on logout. */}
        <RouterProvider router={router} useTransitions={false} />
      </QueryClientProvider>
    </ServicesProvider>
  );
}
