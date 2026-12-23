// @vitest-environment node
import { expect, test } from 'vitest';
import { createApiClient } from '../../../api/createApiClient';
import { createAuthService } from './authService';

function serviceAnswering(response: () => Response) {
  const requests: Request[] = [];
  const service = createAuthService(
    createApiClient({
      baseUrl: 'https://api.test',
      fetch: async (request) => {
        requests.push(request);
        return response();
      },
    }),
  );
  return { service, requests };
}

test('sends cookies on every request and the CSRF header on unsafe ones', async () => {
  const { service, requests } = serviceAnswering(() =>
    Response.json({ role: 'Member' }),
  );

  await service.me();
  await service.login('hemmelig');
  await service.logout();

  expect(
    requests.map((r) => [
      r.method,
      r.credentials,
      r.headers.get('X-Requested-With'),
    ]),
  ).toEqual([
    ['GET', 'include', null],
    ['POST', 'include', 'tsk-site'],
    ['POST', 'include', 'tsk-site'],
  ]);
});

test.each([
  [
    'a problem code',
    () => Response.json({ code: 'wrong_password' }, { status: 401 }),
    'wrong_password',
  ],
  [
    'an error without a body',
    () => new Response(null, { status: 502 }),
    'unavailable',
  ],
  [
    'a page instead of JSON',
    () => new Response('<!doctype html>'),
    'unavailable',
  ],
  [
    'a network failure',
    () => {
      throw new TypeError('fetch failed');
    },
    'unavailable',
  ],
])('turns %s into an error code', async (_, response, code) => {
  const { service } = serviceAnswering(response);

  await expect(service.login('x')).rejects.toMatchObject({ code });
});
