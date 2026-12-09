import { useSyncExternalStore } from 'react';
import type { SessionState, SessionStore } from './session';

/** The current session, re-rendering on every change. */
export function useSession(store: SessionStore): SessionState {
  return useSyncExternalStore(store.subscribe, store.getState, store.getState);
}
