import { useSession } from '@bridle/api-client';
import { Navigate, Outlet, useLocation } from 'react-router';
import { Spinner } from '@/components/ui/spinner';
import { apiClient } from '@/lib/api';

/** Renders the protected routes once a session exists; sends everyone else to the login page. */
export function RequireAuth() {
  const session = useSession(apiClient.session);
  const location = useLocation();

  if (session.status === 'restoring') {
    return (
      <div
        className="grid min-h-dvh place-items-center text-ink-faint"
        role="status"
        aria-label="Loading"
      >
        <Spinner />
      </div>
    );
  }

  if (session.status === 'anonymous') {
    return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />;
  }

  return <Outlet />;
}
