import { useSession } from '@bridle/api-client';
import { apiClient } from '@/lib/api';

/** True when the signed-in user's role grants the permission. Hide controls with it; the API enforces it. */
export function useCan(permission: string): boolean {
  const session = useSession(apiClient.session);
  return session.user?.permissions.includes(permission) ?? false;
}
