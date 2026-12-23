import type { ApiClient } from '../../../api/createApiClient';
import type { components } from '../../../api/schema';

export type Role = components['schemas']['Role'];
export type Session = components['schemas']['SessionResponse'];

/** A failed API call. `code` is the stable ProblemDetails code, or `unavailable`. */
export class ApiError extends Error {
  readonly code: string;

  constructor(code: string) {
    super(code);
    this.name = 'ApiError';
    this.code = code;
  }
}

export interface AuthService {
  me(): Promise<Session>;
  login(password: string): Promise<Session>;
  logout(): Promise<void>;
}

const timeoutMs = 10_000;

interface ApiResult<T> {
  data?: T;
  error?: unknown;
  response: Response;
}

async function call<T>(request: Promise<ApiResult<T>>): Promise<T | undefined> {
  let result: ApiResult<T>;
  try {
    result = await request;
  } catch {
    // Network failure, CORS rejection, timeout or a body that is not JSON.
    throw new ApiError('unavailable');
  }

  if (!result.response.ok) {
    const code = (result.error as { code?: unknown } | undefined)?.code;
    throw new ApiError(typeof code === 'string' ? code : 'unavailable');
  }

  return result.data;
}

export function createAuthService(client: ApiClient): AuthService {
  async function session(request: Promise<ApiResult<Session>>) {
    const data = await call(request);
    if (!data?.role) {
      throw new ApiError('unavailable');
    }
    return data;
  }

  return {
    me: () =>
      session(
        client.GET('/api/auth/me', { signal: AbortSignal.timeout(timeoutMs) }),
      ),
    login: (password) =>
      session(
        client.POST('/api/auth/login', {
          body: { password },
          signal: AbortSignal.timeout(timeoutMs),
        }),
      ),
    logout: async () => {
      await call(
        client.POST('/api/auth/logout', {
          signal: AbortSignal.timeout(timeoutMs),
        }),
      );
    },
  };
}
