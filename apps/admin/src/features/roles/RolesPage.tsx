import type { RoleDto } from '@bridle/api-client';
import { useQuery } from '@tanstack/react-query';
import { Lock, Pencil, Plus, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { useCan, useCovers } from '@/auth/use-can';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { Spinner } from '@/components/ui/spinner';
import { errorMessage } from '@/lib/messages';
import { RoleDialog } from './RoleDialog';
import { rolesQuery, useDeleteRole } from './roles-api';

export default function RolesPage() {
  const roles = useQuery(rolesQuery());
  const canWrite = useCan('roles.write');
  const covers = useCovers();
  const [editing, setEditing] = useState<{ role: RoleDto | null } | null>(null);
  const [deleting, setDeleting] = useState<RoleDto | null>(null);
  const items = roles.data?.items ?? [];

  return (
    <div className="mx-auto max-w-5xl">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-[28px] leading-tight font-semibold tracking-tight">Roles</h1>
          <p className="mt-1 text-ink-muted">
            A role is a set of permissions. Every user has exactly one.
          </p>
        </div>
        {canWrite ? (
          <Button onClick={() => setEditing({ role: null })}>
            <Plus className="size-[18px]" aria-hidden />
            New role
          </Button>
        ) : null}
      </header>

      <section aria-label="Roles" className="mt-7">
        {roles.isPending ? (
          <div className="grid h-40 place-items-center text-ink-faint">
            <Spinner />
          </div>
        ) : roles.isError ? (
          <div
            role="alert"
            className="rounded-panel border border-danger/30 bg-danger-soft px-5 py-6"
          >
            <p className="font-medium text-danger">{errorMessage(roles.error)}</p>
          </div>
        ) : (
          <ul className="divide-y divide-line overflow-hidden rounded-panel border border-line bg-surface">
            {items.map((role) => (
              <li key={role.id} className="group flex gap-4 px-4 py-4 sm:px-5">
                <div className="min-w-0 flex-1">
                  <div className="flex flex-wrap items-center gap-x-2.5 gap-y-1">
                    <h2 className="text-[16px] font-semibold">{role.name}</h2>
                    {role.isSystem ? (
                      <span className="inline-flex items-center gap-1 rounded-full bg-accent-soft px-2 py-0.5 font-mono text-[11px] font-medium tracking-wide text-accent-strong uppercase">
                        <Lock className="size-3" aria-hidden />
                        System
                      </span>
                    ) : null}
                  </div>
                  <p className="mt-1 text-[15px] text-ink-muted">
                    {role.userCount} {role.userCount === 1 ? 'user' : 'users'} ·{' '}
                    {role.permissions.length}{' '}
                    {role.permissions.length === 1 ? 'permission' : 'permissions'}
                  </p>
                  {role.permissions.length > 0 ? (
                    <p className="mt-2 flex flex-wrap gap-1.5">
                      {role.permissions.map((permission) => (
                        <span
                          key={permission}
                          className="rounded-md bg-sunken px-1.5 py-0.5 font-mono text-xs text-ink-muted"
                        >
                          {permission}
                        </span>
                      ))}
                    </p>
                  ) : null}
                </div>
                {canWrite && !role.isSystem && covers(role.permissions) ? (
                  <div className="flex shrink-0 items-start gap-1 sm:opacity-70 sm:transition-opacity sm:group-hover:opacity-100">
                    <button
                      type="button"
                      onClick={() => setEditing({ role })}
                      className="grid size-11 place-items-center rounded-control text-ink-muted hover:bg-sunken hover:text-ink"
                      aria-label={`Edit ${role.name}`}
                    >
                      <Pencil className="size-[18px]" />
                    </button>
                    <button
                      type="button"
                      onClick={() => setDeleting(role)}
                      className="grid size-11 place-items-center rounded-control text-ink-muted hover:bg-danger-soft hover:text-danger"
                      aria-label={`Delete ${role.name}`}
                    >
                      <Trash2 className="size-[18px]" />
                    </button>
                  </div>
                ) : null}
              </li>
            ))}
          </ul>
        )}
      </section>

      <RoleDialog
        open={editing !== null}
        onOpenChange={(open) => !open && setEditing(null)}
        role={editing?.role ?? null}
      />
      <DeleteRoleDialog role={deleting} onClose={() => setDeleting(null)} />
    </div>
  );
}

function DeleteRoleDialog({ role, onClose }: { role: RoleDto | null; onClose: () => void }) {
  const remove = useDeleteRole();

  const confirm = async () => {
    if (!role) return;
    try {
      await remove.mutateAsync(role.id);
      onClose();
    } catch {
      // Shown below.
    }
  };

  return (
    <Dialog
      size="compact"
      open={role !== null}
      onOpenChange={(open) => {
        if (!open) {
          remove.reset();
          onClose();
        }
      }}
      title="Delete this role?"
      description={role ? `“${role.name}” can only be deleted while no user holds it.` : undefined}
    >
      <div className="flex flex-col gap-4 px-5 py-5 sm:px-6">
        {remove.isError ? (
          <p role="alert" className="text-sm text-danger">
            {errorMessage(remove.error)}
          </p>
        ) : null}
        <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
          <Button variant="secondary" onClick={onClose}>
            Keep it
          </Button>
          <Button variant="danger" busy={remove.isPending} onClick={confirm}>
            Delete
          </Button>
        </div>
      </div>
    </Dialog>
  );
}
