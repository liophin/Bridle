import type { components } from './schema.gen';

export type CurrentUser = components['schemas']['CurrentUserDto'];
export type AuthSession = components['schemas']['AuthSession'];

/**
 * `restoring` until the start-up refresh answers; then `authenticated` or `anonymous`. Guards wait while
 * restoring, so a reload never flashes the login page for a signed-in user.
 */
export type SessionStatus = 'restoring' | 'authenticated' | 'anonymous';

export interface SessionState {
  status: SessionStatus;
  accessToken: string | null;
  user: CurrentUser | null;
}

export interface SessionStore {
  getState(): SessionState;
  subscribe(listener: () => void): () => void;
  set(session: AuthSession): void;
  clear(): void;
}

/**
 * The access token lives only in memory: script injected into the page cannot read it from storage, and a
 * reload restores it through the HttpOnly refresh cookie.
 */
export function createSessionStore(): SessionStore {
  let state: SessionState = { status: 'restoring', accessToken: null, user: null };
  const listeners = new Set<() => void>();
  const emit = () => listeners.forEach((listener) => listener());

  return {
    getState: () => state,
    subscribe(listener) {
      listeners.add(listener);
      return () => listeners.delete(listener);
    },
    set(session) {
      state = { status: 'authenticated', accessToken: session.accessToken, user: session.user };
      emit();
    },
    clear() {
      state = { status: 'anonymous', accessToken: null, user: null };
      emit();
    },
  };
}
