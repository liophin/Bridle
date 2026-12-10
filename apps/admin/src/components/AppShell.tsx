import { useSession } from '@bridle/api-client';
import { KeyRound, LogOut } from 'lucide-react';
import { useState } from 'react';
import { NavLink, Outlet, useNavigate } from 'react-router';
import { Logo } from '@/components/Logo';
import { navigation } from '@/components/navigation';
import { ChangePasswordDialog } from '@/features/account/ChangePasswordDialog';
import { apiClient, queryClient } from '@/lib/api';
import { cn } from '@/lib/cn';

export function AppShell() {
  const session = useSession(apiClient.session);
  const navigate = useNavigate();
  const [changingPassword, setChangingPassword] = useState(false);
  const items = navigation.filter((item) => session.user?.permissions.includes(item.permission));
  const initials = (session.user?.displayName ?? '?')
    .split(/\s+/)
    .map((part) => part[0])
    .join('')
    .slice(0, 2)
    .toUpperCase();

  const signOut = async () => {
    await apiClient.signOut();
    queryClient.clear();
    await navigate('/login', { replace: true });
  };

  return (
    <div className="min-h-dvh lg:grid lg:grid-cols-[248px_minmax(0,1fr)]">
      <aside className="hidden border-r border-line bg-sunken/60 lg:sticky lg:top-0 lg:flex lg:h-dvh lg:flex-col lg:px-4 lg:py-6">
        <Logo className="px-2" />
        <nav aria-label="Main" className="mt-10 flex flex-col gap-1">
          {items.map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              className={({ isActive }) =>
                cn(
                  'flex h-10 items-center gap-3 rounded-control px-3 text-[15px] font-medium transition-colors',
                  isActive
                    ? 'bg-surface text-ink ring-1 ring-line'
                    : 'text-ink-muted hover:bg-surface/70 hover:text-ink',
                )
              }
            >
              <item.icon className="size-[18px]" aria-hidden />
              {item.label}
            </NavLink>
          ))}
        </nav>
        <div className="mt-auto border-t border-line px-2 pt-5">
          <div className="flex items-center gap-3">
            <span className="grid size-9 shrink-0 place-items-center rounded-full bg-ink font-mono text-xs text-paper">
              {initials}
            </span>
            <div className="min-w-0 flex-1">
              <p className="truncate text-sm font-medium">{session.user?.displayName}</p>
              <p className="truncate font-mono text-xs text-ink-faint">{session.user?.role}</p>
            </div>
          </div>
          <div className="mt-3 flex gap-1">
            <button
              type="button"
              onClick={() => setChangingPassword(true)}
              className="flex h-9 flex-1 items-center justify-center gap-2 rounded-control text-sm text-ink-muted hover:bg-surface hover:text-ink"
            >
              <KeyRound className="size-4" aria-hidden />
              Password
            </button>
            <button
              type="button"
              onClick={signOut}
              className="flex h-9 flex-1 items-center justify-center gap-2 rounded-control text-sm text-ink-muted hover:bg-surface hover:text-ink"
            >
              <LogOut className="size-4" aria-hidden />
              Sign out
            </button>
          </div>
        </div>
      </aside>

      <header className="sticky top-0 z-30 border-b border-line bg-paper/90 pt-[env(safe-area-inset-top)] backdrop-blur lg:hidden">
        <div className="flex items-center justify-between px-4">
          <div className="flex h-14 items-center">
            <Logo />
          </div>
          <div className="flex items-center">
            <button
              type="button"
              onClick={() => setChangingPassword(true)}
              className="grid size-11 place-items-center rounded-control text-ink-muted hover:bg-sunken hover:text-ink"
              aria-label="Change password"
            >
              <KeyRound className="size-[18px]" />
            </button>
            <button
              type="button"
              onClick={signOut}
              className="flex h-11 items-center gap-2 rounded-control px-3 text-sm font-medium text-ink-muted hover:bg-sunken hover:text-ink"
            >
              <LogOut className="size-4" aria-hidden />
              Sign out
            </button>
          </div>
        </div>
        {items.length > 1 ? (
          <nav
            aria-label="Main"
            className="flex gap-1 overflow-x-auto px-3 pb-2 [scrollbar-width:none] [&::-webkit-scrollbar]:hidden"
          >
            {items.map((item) => (
              <NavLink
                key={item.to}
                to={item.to}
                className={({ isActive }) =>
                  cn(
                    'flex h-10 shrink-0 items-center gap-2 rounded-control px-3 text-sm font-medium',
                    isActive
                      ? 'bg-ink text-paper'
                      : 'text-ink-muted hover:bg-sunken hover:text-ink',
                  )
                }
              >
                <item.icon className="size-4" aria-hidden />
                {item.label}
              </NavLink>
            ))}
          </nav>
        ) : null}
      </header>

      <main className="min-w-0 px-4 pt-6 pb-[max(2rem,env(safe-area-inset-bottom))] sm:px-8 lg:px-12 lg:pt-10">
        <Outlet />
      </main>

      <ChangePasswordDialog open={changingPassword} onOpenChange={setChangingPassword} />
    </div>
  );
}
