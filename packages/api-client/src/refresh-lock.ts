/**
 * Serialises session refreshes across browser tabs. Refresh tokens rotate and the API treats a reused token as
 * theft, ending the whole sign-in. Tabs share the cookie, so two tabs refreshing at once would present the same
 * token twice. A tab that finds the lock held waits for it, then refreshes with the cookie the other tab rotated.
 *
 * Storage access is guarded: where localStorage is unavailable the lock degrades to single-tab behaviour.
 */
export const REFRESH_LOCK_TTL_MS = 10_000;
const POLL_MS = 100;

export interface RefreshLock {
  acquire(): Promise<void>;
  release(): void;
}

export function createRefreshLock(key: string): RefreshLock {
  const heldSince = (): number | null => {
    try {
      const raw = localStorage.getItem(key);
      return raw === null ? null : Number(raw);
    } catch {
      return null;
    }
  };

  // A tab closed or reloaded mid-refresh must not leave the lock held for the whole TTL.
  const releaseOnLeave = () => release();

  const release = () => {
    globalThis.removeEventListener?.('pagehide', releaseOnLeave);
    try {
      localStorage.removeItem(key);
    } catch {
      // See tryAcquire.
    }
  };

  const tryAcquire = (): boolean => {
    const since = heldSince();
    if (since !== null && Date.now() - since < REFRESH_LOCK_TTL_MS) return false;
    try {
      localStorage.setItem(key, String(Date.now()));
    } catch {
      // Nothing to coordinate through: behave as the only tab.
    }
    globalThis.addEventListener?.('pagehide', releaseOnLeave);
    return true;
  };

  return {
    async acquire() {
      while (!tryAcquire()) {
        await new Promise((resolve) => setTimeout(resolve, POLL_MS));
      }
    },
    release,
  };
}
