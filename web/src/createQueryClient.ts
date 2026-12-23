import { QueryClient } from '@tanstack/react-query';

export function createQueryClient() {
  return new QueryClient({
    defaultOptions: {
      // 'always', or an offline browser would wait forever instead of showing the error.
      queries: { retry: 1, networkMode: 'always' },
      mutations: { networkMode: 'always' },
    },
  });
}
