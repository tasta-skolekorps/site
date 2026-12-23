import createClient from 'openapi-fetch';
import type { paths } from './schema';

const safeMethods = new Set(['GET', 'HEAD', 'OPTIONS', 'TRACE']);

export type ApiClient = ReturnType<typeof createApiClient>;

export interface ApiClientOptions {
  /** Empty for same-origin, as with the dev proxy. */
  baseUrl: string;
  fetch?: (request: Request) => Promise<Response>;
}

// The only place that decides how requests are sent. See ADR-0007.
export function createApiClient(options: ApiClientOptions) {
  const client = createClient<paths>({ ...options, credentials: 'include' });

  client.use({
    onRequest({ request }) {
      if (!safeMethods.has(request.method)) {
        request.headers.set('X-Requested-With', 'tsk-site');
      }
      return request;
    },
  });

  return client;
}
