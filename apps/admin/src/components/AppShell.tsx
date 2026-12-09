import { useSession } from '@bridle/api-client';
import { LogOut, NotebookPen, type LucideIcon } from 'lucide-react';
import { NavLink, Outlet, useNavigate } from 'react-router';
import { Logo } from '@/components/Logo';
import { apiClient, queryClient } from '@/lib/api';
import { cn } from '@/lib/cn';

interface NavItem {
  to: string;
  label: string;
  icon: LucideIcon;
  /** Hidden unless the user's role grants it. */
  permission: string;
}

/** The navigation. A new feature adds one line here. */
const navigation: NavItem[] = [
  { to: '/notes', label: 'Notes', icon: NotebookPen, permission: 'notes.read' },
];

export function AppShell() {
  const session = useSession(apiClient.session);
  const navigate = useNavigate();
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
        <div className="mt-auto flex items-center gap-3 border-t border-line px-2 pt-5">
          <span className="grid size-9 shrink-0 place-items-center rounded-full bg-ink font-mono text-xs text-paper">
            {initials}
          </span>
          <div className="min-w-0 flex-1">
            <p className="truncate text-sm font-medium">{session.user?.displayName}</p>
            <p className="truncate font-mono text-xs text-ink-faint">{session.user?.role}</p>
          </div>
          <button
            type="button"
            onClick={signOut}
            className="grid size-9 place-items-center rounded-control text-ink-muted hover:bg-surface hover:text-ink"
            aria-label="Sign out"
            title="Sign out"
          >
            <LogOut className="size-[18px]" />
          </button>
        </div>
      </aside>

      <header className="sticky top-0 z-30 flex items-center justify-between border-b border-line bg-paper/90 px-4 pt-[env(safe-area-inset-top)] backdrop-blur lg:hidden">
        <div className="flex h-14 items-center gap-5">
          <Logo />
        </div>
        <button
          type="button"
          onClick={signOut}
          className="flex h-11 items-center gap-2 rounded-control px-3 text-sm font-medium text-ink-muted hover:bg-sunken hover:text-ink"
        >
          <LogOut className="size-4" aria-hidden />
          Sign out
        </button>
      </header>

      <main className="min-w-0 px-4 pt-6 pb-[max(2rem,env(safe-area-inset-bottom))] sm:px-8 lg:px-12 lg:pt-10">
        <Outlet />
      </main>
    </div>
  );
}
