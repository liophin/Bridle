import type { UserDto } from '@bridle/api-client';
import { useQuery } from '@tanstack/react-query';
import { ChevronLeft, ChevronRight, Pencil, Plus, Power, Search } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useCan, useCovers } from '@/auth/use-can';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Spinner } from '@/components/ui/spinner';
import { useSession } from '@bridle/api-client';
import { apiClient } from '@/lib/api';
import { cn } from '@/lib/cn';
import { formatDateTime, formatRelative } from '@/lib/format';
import { errorMessage } from '@/lib/messages';
import { rolesQuery } from '@/features/roles/roles-api';
import { UserDialog } from './UserDialog';
import { useSetUserActive, usersListQuery } from './users-api';
import { useUsersParams, type UserStatus, type UsersSort } from './users-params';

const sortLabels: Record<UsersSort, string> = {
  name: 'Name A–Z',
  '-name': 'Name Z–A',
  email: 'Email',
  '-lastSignInAt': 'Recently signed in',
  '-createdAt': 'Newest first',
};

const statusLabels: Record<UserStatus, string> = {
  all: 'All',
  active: 'Active',
  inactive: 'Inactive',
};

export default function UsersPage() {
  const [params, update] = useUsersParams();
  const users = useQuery(usersListQuery(params));
  const canWrite = useCan('users.write');
  const covers = useCovers();
  const me = useSession(apiClient.session).user?.id;
  const [editing, setEditing] = useState<{ user: UserDto | null } | null>(null);
  const [toggling, setToggling] = useState<UserDto | null>(null);
  const [draft, setDraft] = useState(params.search);

  useEffect(() => {
    if (draft === params.search) return;
    const timer = setTimeout(() => update({ search: draft.trim() }), 300);
    return () => clearTimeout(timer);
  }, [draft, params.search, update]);

  const page = users.data;
  const roleList = useQuery(rolesQuery());
  // A user whose role holds permissions the caller lacks is out of reach; the API would refuse anyway.
  const manageable = (user: UserDto) =>
    covers(roleList.data?.items.find((role) => role.id === user.roleId)?.permissions ?? []);

  return (
    <div className="mx-auto max-w-5xl">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-[28px] leading-tight font-semibold tracking-tight">Users</h1>
          <p className="mt-1 text-ink-muted">
            {page ? `${page.totalCount} ${page.totalCount === 1 ? 'user' : 'users'}` : 'Loading…'}
            {users.isFetching && page ? (
              <Spinner className="ml-2 size-3.5 align-[-2px] text-ink-faint" />
            ) : null}
          </p>
        </div>
        {canWrite ? (
          <Button onClick={() => setEditing({ user: null })}>
            <Plus className="size-[18px]" aria-hidden />
            New user
          </Button>
        ) : null}
      </header>

      <div className="mt-7 flex flex-col gap-3 sm:flex-row sm:items-center">
        <div className="relative flex-1">
          <Search
            className="pointer-events-none absolute top-1/2 left-3.5 size-[18px] -translate-y-1/2 text-ink-faint"
            aria-hidden
          />
          <Input
            type="search"
            value={draft}
            onChange={(event) => setDraft(event.target.value)}
            placeholder="Search names and emails"
            aria-label="Search users"
            className="pl-10"
            maxLength={100}
          />
        </div>
        <div className="flex flex-wrap gap-3">
          <div
            role="radiogroup"
            aria-label="Status filter"
            className="flex h-11 min-w-[220px] flex-1 rounded-control border border-line-strong bg-surface p-1 sm:flex-none"
          >
            {(Object.keys(statusLabels) as UserStatus[]).map((value) => (
              <button
                key={value}
                type="button"
                role="radio"
                aria-checked={params.status === value}
                onClick={() => update({ status: value })}
                className={cn(
                  'flex-1 rounded-[7px] px-3 text-sm font-medium transition-colors sm:flex-none',
                  params.status === value ? 'bg-ink text-paper' : 'text-ink-muted hover:text-ink',
                )}
              >
                {statusLabels[value]}
              </button>
            ))}
          </div>
          <select
            value={params.sort}
            onChange={(event) => update({ sort: event.target.value as UsersSort })}
            aria-label="Sort users"
            className="h-11 min-w-[150px] flex-1 rounded-control border border-line-strong bg-surface pr-8 pl-3 text-sm font-medium sm:flex-none"
          >
            {(Object.keys(sortLabels) as UsersSort[]).map((value) => (
              <option key={value} value={value}>
                {sortLabels[value]}
              </option>
            ))}
          </select>
        </div>
      </div>

      <section aria-label="Users" className="mt-6">
        {users.isPending ? (
          <div className="grid h-40 place-items-center text-ink-faint">
            <Spinner />
          </div>
        ) : users.isError ? (
          <div
            role="alert"
            className="rounded-panel border border-danger/30 bg-danger-soft px-5 py-6"
          >
            <p className="font-medium text-danger">{errorMessage(users.error)}</p>
            <Button variant="secondary" size="sm" className="mt-4" onClick={() => users.refetch()}>
              Try again
            </Button>
          </div>
        ) : page && page.items.length === 0 ? (
          <div className="rounded-panel border border-dashed border-line-strong px-6 py-14 text-center">
            <p className="text-lg font-semibold">No users match</p>
            <p className="mx-auto mt-2 max-w-sm text-ink-muted">
              Try a shorter search, or switch the filter back to All.
            </p>
          </div>
        ) : page ? (
          <ul className="divide-y divide-line overflow-hidden rounded-panel border border-line bg-surface">
            {page.items.map((user) => (
              <UserRow
                key={user.id}
                user={user}
                isMe={user.id === me}
                onEdit={canWrite && manageable(user) ? () => setEditing({ user }) : undefined}
                onToggle={
                  canWrite && user.id !== me && manageable(user)
                    ? () => setToggling(user)
                    : undefined
                }
              />
            ))}
          </ul>
        ) : null}
      </section>

      {page && (page.totalPages ?? 0) > 1 ? (
        <nav aria-label="Pagination" className="mt-5 flex items-center justify-between gap-4">
          <p className="font-mono text-xs text-ink-faint">
            Page {page.page} of {page.totalPages}
          </p>
          <div className="flex gap-2">
            <Button
              variant="secondary"
              size="sm"
              disabled={page.page <= 1}
              onClick={() => update({ page: page.page - 1 })}
            >
              <ChevronLeft className="size-4" aria-hidden />
              Previous
            </Button>
            <Button
              variant="secondary"
              size="sm"
              disabled={page.page >= (page.totalPages ?? 1)}
              onClick={() => update({ page: page.page + 1 })}
            >
              Next
              <ChevronRight className="size-4" aria-hidden />
            </Button>
          </div>
        </nav>
      ) : null}

      <UserDialog
        open={editing !== null}
        onOpenChange={(open) => !open && setEditing(null)}
        user={editing?.user ?? null}
      />
      <SetActiveDialog user={toggling} onClose={() => setToggling(null)} />
    </div>
  );
}

function UserRow({
  user,
  isMe,
  onEdit,
  onToggle,
}: {
  user: UserDto;
  isMe: boolean;
  onEdit?: () => void;
  onToggle?: () => void;
}) {
  const initials = user.displayName
    .split(/\s+/)
    .map((part) => part[0])
    .join('')
    .slice(0, 2)
    .toUpperCase();

  return (
    <li
      className={cn(
        'group flex items-center gap-4 px-4 py-4 sm:px-5',
        !user.isActive && 'bg-sunken/50',
      )}
    >
      <span
        aria-hidden
        className={cn(
          'grid size-10 shrink-0 place-items-center rounded-full font-mono text-xs',
          user.isActive ? 'bg-ink text-paper' : 'bg-line text-ink-muted',
        )}
      >
        {initials}
      </span>
      <div className="min-w-0 flex-1">
        <div className="flex flex-wrap items-center gap-x-2.5 gap-y-1">
          <h2
            className={cn('truncate text-[16px] font-semibold', !user.isActive && 'text-ink-muted')}
          >
            {user.displayName}
          </h2>
          {isMe ? <span className="font-mono text-xs text-ink-faint">(you)</span> : null}
          <span className="rounded-full border border-line-strong px-2 py-0.5 text-xs font-medium text-ink-muted">
            {user.roleName}
          </span>
          {!user.isActive ? (
            <span className="rounded-full bg-danger-soft px-2 py-0.5 font-mono text-[11px] font-medium tracking-wide text-danger uppercase">
              Inactive
            </span>
          ) : null}
        </div>
        <p className="mt-1 truncate text-[15px] text-ink-muted">{user.email}</p>
        <p className="mt-1 font-mono text-xs text-ink-faint">
          {user.lastSignInAt ? (
            <time dateTime={user.lastSignInAt} title={formatDateTime(user.lastSignInAt)}>
              Signed in {formatRelative(user.lastSignInAt)}
            </time>
          ) : (
            'Never signed in'
          )}
        </p>
      </div>
      {onEdit || onToggle ? (
        <div className="flex shrink-0 items-center gap-1 sm:opacity-70 sm:transition-opacity sm:group-hover:opacity-100">
          {onEdit ? (
            <button
              type="button"
              onClick={onEdit}
              className="grid size-11 place-items-center rounded-control text-ink-muted hover:bg-sunken hover:text-ink"
              aria-label={`Edit ${user.displayName}`}
            >
              <Pencil className="size-[18px]" />
            </button>
          ) : null}
          {onToggle ? (
            <button
              type="button"
              onClick={onToggle}
              className={cn(
                'grid size-11 place-items-center rounded-control text-ink-muted',
                user.isActive
                  ? 'hover:bg-danger-soft hover:text-danger'
                  : 'hover:bg-sunken hover:text-success',
              )}
              aria-label={`${user.isActive ? 'Deactivate' : 'Activate'} ${user.displayName}`}
            >
              <Power className="size-[18px]" />
            </button>
          ) : null}
        </div>
      ) : null}
    </li>
  );
}

function SetActiveDialog({ user, onClose }: { user: UserDto | null; onClose: () => void }) {
  const setActive = useSetUserActive();
  const deactivating = user?.isActive ?? true;

  const confirm = async () => {
    if (!user) return;
    try {
      await setActive.mutateAsync({ id: user.id, isActive: !user.isActive });
      onClose();
    } catch {
      // Shown below; the dialog stays open.
    }
  };

  return (
    <Dialog
      size="compact"
      open={user !== null}
      onOpenChange={(open) => {
        if (!open) {
          setActive.reset();
          onClose();
        }
      }}
      title={deactivating ? 'Deactivate this user?' : 'Activate this user?'}
      description={
        user
          ? deactivating
            ? `${user.displayName} is signed out everywhere and cannot sign in until reactivated. Their history stays.`
            : `${user.displayName} can sign in again with their existing password.`
          : undefined
      }
    >
      <div className="flex flex-col gap-4 px-5 py-5 sm:px-6">
        {setActive.isError ? (
          <p role="alert" className="text-sm text-danger">
            {errorMessage(setActive.error)}
          </p>
        ) : null}
        <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
          <Button variant="secondary" onClick={onClose}>
            Cancel
          </Button>
          <Button
            variant={deactivating ? 'danger' : 'primary'}
            busy={setActive.isPending}
            onClick={confirm}
          >
            {deactivating ? 'Deactivate' : 'Activate'}
          </Button>
        </div>
      </div>
    </Dialog>
  );
}
