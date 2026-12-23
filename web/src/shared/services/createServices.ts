import {
  createApiClient,
  type ApiClientOptions,
} from '../../api/createApiClient';
import {
  createAuthService,
  type AuthService,
} from '../../features/auth/services/authService';

export interface Services {
  auth: AuthService;
}

export function createServices(config: ApiClientOptions): Services {
  const client = createApiClient(config);
  return { auth: createAuthService(client) };
}
