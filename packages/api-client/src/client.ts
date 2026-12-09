import createClient, { type Client, type Middleware } from 'openapi-fetch';
import { networkError, toApiError } from './errors';
import { createRefreshLock } from './refresh-lock';
import { createSessionStore, type AuthSession, type SessionStore } from './session';
import type { paths } from './schema.gen';

/**
 * What a refresh settled. Only `rejected` (the API refused the cookie) ends the session; `unavailable`
 * (offline, API restarting, rate limited) decides nothing and keeps it.
 */
export type RefreshOutcome = 'refreshed' | 'rejected' | 'unavailable';

export interface ApiClientOptions {
  /** '' in the browser: requests stay same-origin through the dev proxy or the reverse proxy. */
  baseUrl?: string;
  /** Called when a refused refresh ends the session (not on an explicit sign-out). */
  onSessionEnded?: () => void;
  /** For tests. */
  fetch?: typeof fetch;
  session?: SessionStore;
}

export interface ApiClient {
  /** The typed client: paths, parameters and bodies are checked against the OpenAPI document. */
  http: Client<paths>;
  session: SessionStore;
  signIn(email: string, password: string): Promise<AuthSession>;
  signOut(): Promise<void>;
  /** The start-up restore: turns `restoring` into `authenticated` or `anonymous`. */
  restore(): Promise<void>;
}

/** Anonymous credential endpoints: a 401 there is an answer, not an expired token. */
const CREDENTIAL_PATHS = ['/api/auth/login', '/api/auth/refresh', '/api/auth/logout'];

export function createApiClient(options: ApiClientOptions = {}): ApiClient {
  const baseUrl = options.baseUrl ?? '';
  const fetchImpl = options.fetch ?? ((input, init) => globalThis.fetch(input, init));
  const session = options.session ?? createSessionStore();
  const lock = createRefreshLock('bridle.refresh-lock');
  const http = createClient<paths>({ baseUrl, credentials: 'include', fetch: fetchImpl });

  let refreshInFlight: Promise<RefreshOutcome> | null = null;

  async function refresh(): Promise<RefreshOutcome> {
    await lock.acquire();
    try {
      const response = await fetchImpl(
        new Request(`${baseUrl}/api/auth/refresh`, { method: 'POST', credentials: 'include' }),
      );
      const body = (await response.json().catch(() => null)) as {
        success?: boolean;
        data?: AuthSession;
      } | null;
      if (response.ok && body?.success && body.data) {
        session.set(body.data);
        return 'refreshed';
      }
      if (response.status === 401) {
        const hadSession = session.getState().status === 'authenticated';
        session.clear();
        if (hadSession) options.onSessionEnded?.();
        return 'rejected';
      }
      return 'unavailable';
    } catch {
      return 'unavailable';
    } finally {
      lock.release();
    }
  }

  /** One refresh at a time per tab; every request that failed with 401 waits for the same one. */
  function renew(): Promise<RefreshOutcome> {
    refreshInFlight ??= refresh().finally(() => {
      refreshInFlight = null;
    });
    return refreshInFlight;
  }

  // Requests are cloned before they are sent, so one that fails with 401 can be retried once after a refresh.
  const retryable = new Map<string, Request>();
  const isCredentialPath = (url: string) => CREDENTIAL_PATHS.some((path) => url.includes(path));

  const auth: Middleware = {
    onRequest({ request, id }) {
      const token = session.getState().accessToken;
      if (token && !isCredentialPath(request.url)) {
        request.headers.set('Authorization', `Bearer ${token}`);
      }
      if (!isCredentialPath(request.url)) {
        retryable.set(id, request.clone());
      }
      return request;
    },
    async onResponse({ response, id }) {
      const original = retryable.get(id);
      retryable.delete(id);
      if (response.status !== 401 || !original) return response;

      if ((await renew()) !== 'refreshed') return response;
      original.headers.set('Authorization', `Bearer ${session.getState().accessToken}`);
      return fetchImpl(original);
    },
    onError({ id }) {
      retryable.delete(id);
    },
  };
  http.use(auth);

  return {
    http,
    session,
    async signIn(email, password) {
      const data = await unwrap(http.POST('/api/auth/login', { body: { email, password } }));
      session.set(data);
      return data;
    },
    async signOut() {
      try {
        await http.POST('/api/auth/logout');
      } finally {
        session.clear();
      }
    },
    async restore() {
      if ((await renew()) !== 'refreshed') session.clear();
    },
  };
}

interface Envelope<T> {
  success: boolean;
  data: T | null;
}

interface FetchResult<T> {
  data?: Envelope<T>;
  error?: unknown;
  response: Response;
}

/**
 * Awaits a typed call and returns the envelope's `data`, or throws an `ApiError` carrying the error code.
 *
 * @example const note = await unwrap(api.http.GET('/api/notes/{id}', { params: { path: { id } } }));
 */
export async function unwrap<T>(call: Promise<FetchResult<T>>): Promise<T> {
  let result: FetchResult<T>;
  try {
    result = await call;
  } catch (cause) {
    throw networkError(cause);
  }
  if (result.error !== undefined || !result.response.ok || !result.data) {
    throw toApiError(result.response, result.error);
  }
  return result.data.data as T;
}

/** For calls that answer 204 No Content. Throws an `ApiError` on failure. */
export async function send(call: Promise<{ error?: unknown; response: Response }>): Promise<void> {
  let result: { error?: unknown; response: Response };
  try {
    result = await call;
  } catch (cause) {
    throw networkError(cause);
  }
  if (result.error !== undefined || !result.response.ok) {
    throw toApiError(result.response, result.error);
  }
}
