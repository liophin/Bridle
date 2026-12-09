import { useSession } from '@bridle/api-client';
import { apiClient } from '@/lib/api';

/** True when the signed-in user's role grants the permission. Hide controls with it; the API enforces it. */
export function useCan(permission: string): boolean {
  const session = useSession(apiClient.session);
  return session.user?.permissions.includes(permission) ?? false;
}

/**
 * Whether the signed-in user holds every one of `permissions`. The API refuses to let anyone assign, build or
 * manage what they do not hold themselves; the screens use this to hide what would be refused.
 */
export function useCovers(): (permissions: readonly string[]) => boolean {
  const session = useSession(apiClient.session);
  const held = session.user?.permissions ?? [];
  return (permissions) => permissions.every((permission) => held.includes(permission));
}
