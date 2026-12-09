import { beforeEach, describe, expect, it, vi } from 'vitest';
import { createApiClient, unwrap } from './client';

const user = {
  id: 'u1',
  email: 'a@example.test',
  displayName: 'A',
  role: 'Administrator',
  permissions: [],
};
const session = (token: string) => ({
  accessToken: token,
  expiresAt: '2030-01-01T00:00:00Z',
  user,
});
const json = (status: number, body: unknown) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
const ok = (data: unknown) => json(200, { success: true, data, error: null });
const fail = (status: number, code: string) =>
  json(status, { success: false, data: null, error: { code, message: code } });

const page = { items: [], totalCount: 0, page: 1, pageSize: 20, totalPages: 0 };

describe('createApiClient', () => {
  beforeEach(() => localStorage.clear());

  it('signs in and sends the token on later requests', async () => {
    const fetch = vi.fn(async (request: Request) =>
      request.url.endsWith('/api/auth/login') ? ok(session('t1')) : ok(page),
    );
    const client = createApiClient({
      baseUrl: 'http://localhost',
      fetch: fetch as typeof globalThis.fetch,
    });

    await client.signIn('a@example.test', 'secret');
    await unwrap(client.http.GET('/api/notes'));

    const last = fetch.mock.calls.at(-1)?.[0];
    expect(last?.headers.get('Authorization')).toBe('Bearer t1');
    expect(client.session.getState().status).toBe('authenticated');
  });

  it('refreshes once for concurrent 401s and retries each request', async () => {
    let refreshes = 0;
    const fetch = vi.fn(async (request: Request) => {
      if (request.url.endsWith('/api/auth/login')) return ok(session('old'));
      if (request.url.endsWith('/api/auth/refresh')) {
        refreshes += 1;
        return ok(session('new'));
      }
      return request.headers.get('Authorization') === 'Bearer new'
        ? ok(page)
        : fail(401, 'auth.unauthenticated');
    });
    const client = createApiClient({
      baseUrl: 'http://localhost',
      fetch: fetch as typeof globalThis.fetch,
    });
    await client.signIn('a@example.test', 'secret');

    const results = await Promise.all([
      unwrap(client.http.GET('/api/notes')),
      unwrap(client.http.GET('/api/notes')),
      unwrap(client.http.GET('/api/notes')),
    ]);

    expect(results).toHaveLength(3);
    expect(refreshes).toBe(1);
    expect(client.session.getState().accessToken).toBe('new');
  });

  it('ends the session when the refresh is refused', async () => {
    const onSessionEnded = vi.fn();
    const fetch = vi.fn(async (request: Request) => {
      if (request.url.endsWith('/api/auth/login')) return ok(session('old'));
      if (request.url.endsWith('/api/auth/refresh')) return fail(401, 'auth.invalid_refresh_token');
      return fail(401, 'auth.unauthenticated');
    });
    const client = createApiClient({
      baseUrl: 'http://localhost',
      fetch: fetch as typeof globalThis.fetch,
      onSessionEnded,
    });
    await client.signIn('a@example.test', 'secret');

    await expect(unwrap(client.http.GET('/api/notes'))).rejects.toMatchObject({
      code: 'auth.unauthenticated',
    });
    expect(client.session.getState().status).toBe('anonymous');
    expect(onSessionEnded).toHaveBeenCalledOnce();
  });

  it('does not try to refresh after a failed sign-in', async () => {
    const fetch = vi.fn(async () => fail(401, 'auth.invalid_credentials'));
    const client = createApiClient({
      baseUrl: 'http://localhost',
      fetch: fetch as typeof globalThis.fetch,
    });

    await expect(client.signIn('a@example.test', 'wrong')).rejects.toMatchObject({
      code: 'auth.invalid_credentials',
    });
    expect(fetch).toHaveBeenCalledOnce();
  });

  it('restores to anonymous when there is no refresh cookie', async () => {
    const fetch = vi.fn(async () => fail(401, 'auth.invalid_refresh_token'));
    const client = createApiClient({
      baseUrl: 'http://localhost',
      fetch: fetch as typeof globalThis.fetch,
    });

    await client.restore();

    expect(client.session.getState().status).toBe('anonymous');
  });
});
