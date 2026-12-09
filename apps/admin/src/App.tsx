import { lazy, Suspense } from 'react';
import { Navigate, Route, Routes } from 'react-router';
import { LoginPage } from '@/auth/LoginPage';
import { RequireAuth } from '@/auth/RequireAuth';
import { AppShell } from '@/components/AppShell';
import { homeFor } from '@/components/navigation';
import { Spinner } from '@/components/ui/spinner';
import { useSession } from '@bridle/api-client';
import { apiClient } from '@/lib/api';

// Each feature's screens are their own chunk, loaded on first visit.
const NotesPage = lazy(() => import('@/features/notes/NotesPage'));
const UsersPage = lazy(() => import('@/features/users/UsersPage'));
const RolesPage = lazy(() => import('@/features/roles/RolesPage'));

export function App() {
  return (
    <Suspense
      fallback={
        <div className="grid min-h-[50dvh] place-items-center text-ink-faint">
          <Spinner />
        </div>
      }
    >
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route element={<RequireAuth />}>
          <Route element={<AppShell />}>
            <Route index element={<Home />} />
            <Route path="/notes" element={<NotesPage />} />
            <Route path="/users" element={<UsersPage />} />
            <Route path="/roles" element={<RolesPage />} />
          </Route>
        </Route>
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </Suspense>
  );
}

/** Sends the user to the first screen their role can open. */
function Home() {
  const home = homeFor(useSession(apiClient.session).user?.permissions);
  if (home) return <Navigate to={home} replace />;
  return (
    <div className="mx-auto max-w-md pt-16 text-center">
      <h1 className="text-xl font-semibold">Nothing to show yet</h1>
      <p className="mt-2 text-ink-muted">
        Your role does not include any screen. Ask an administrator to give it a permission.
      </p>
    </div>
  );
}
