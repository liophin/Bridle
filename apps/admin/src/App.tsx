import { lazy, Suspense } from 'react';
import { Navigate, Route, Routes } from 'react-router';
import { LoginPage } from '@/auth/LoginPage';
import { RequireAuth } from '@/auth/RequireAuth';
import { AppShell } from '@/components/AppShell';
import { Spinner } from '@/components/ui/spinner';

// Each feature's screens are their own chunk, loaded on first visit.
const NotesPage = lazy(() => import('@/features/notes/NotesPage'));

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
            <Route index element={<Navigate to="/notes" replace />} />
            <Route path="/notes" element={<NotesPage />} />
          </Route>
        </Route>
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </Suspense>
  );
}
