import { isApiError, type RoleDto } from '@bridle/api-client';
import { useQuery } from '@tanstack/react-query';
import { useMemo, useState } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { Spinner } from '@/components/ui/spinner';
import { useCovers } from '@/auth/use-can';
import { errorMessage, fieldMessage } from '@/lib/messages';
import { permissionArea, permissionsQuery, useSaveRole } from './roles-api';

interface RoleDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** The role to edit, or null to create one. */
  role: RoleDto | null;
}

export function RoleDialog({ open, onOpenChange, role }: RoleDialogProps) {
  return (
    <Dialog
      open={open}
      onOpenChange={onOpenChange}
      title={role ? 'Edit role' : 'New role'}
      description="Members get changed permissions on their next request."
    >
      {open ? (
        <RoleForm key={role?.id ?? 'new'} role={role} onDone={() => onOpenChange(false)} />
      ) : null}
    </Dialog>
  );
}

function RoleForm({ role, onDone }: { role: RoleDto | null; onDone: () => void }) {
  const catalogue = useQuery(permissionsQuery());
  const save = useSaveRole();
  const covers = useCovers();
  // Plain state: two inputs do not need a form library, and the server validates both.
  const [name, setName] = useState(role?.name ?? '');
  const [selected, setSelected] = useState<Set<string>>(() => new Set(role?.permissions ?? []));
  const [nameError, setNameError] = useState<string | null>(null);
  const [failure, setFailure] = useState<string | null>(null);

  const areas = useMemo(() => {
    const groups = new Map<string, string[]>();
    for (const permission of catalogue.data ?? []) {
      const area = permissionArea(permission);
      groups.set(area, [...(groups.get(area) ?? []), permission]);
    }
    return [...groups.entries()];
  }, [catalogue.data]);

  const toggle = (permission: string) =>
    setSelected((current) => {
      const next = new Set(current);
      if (next.has(permission)) next.delete(permission);
      else next.add(permission);
      return next;
    });

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setFailure(null);
    setNameError(null);
    if (!name.trim()) {
      setNameError('Give the role a name.');
      return;
    }
    try {
      await save.mutateAsync({
        id: role?.id ?? null,
        body: { name: name.trim(), permissions: [...selected] },
      });
      onDone();
    } catch (error) {
      const nameReason = isApiError(error) ? error.fieldErrors.name?.[0] : undefined;
      if (nameReason) setNameError(fieldMessage(nameReason));
      else setFailure(errorMessage(error));
    }
  };

  return (
    <form onSubmit={submit} noValidate className="flex min-h-0 flex-1 flex-col">
      <div className="flex min-h-0 flex-1 flex-col gap-6 overflow-y-auto px-5 py-5 sm:px-6">
        {failure ? (
          <p
            role="alert"
            className="rounded-control border border-danger/30 bg-danger-soft px-3.5 py-3 text-sm text-danger"
          >
            {failure}
          </p>
        ) : null}
        <Field id="role-name" label="Name" error={nameError ?? undefined}>
          <Input
            id="role-name"
            value={name}
            onChange={(event) => setName(event.target.value)}
            maxLength={64}
            autoFocus
            aria-invalid={nameError ? true : undefined}
            aria-describedby="role-name-help"
          />
        </Field>

        <fieldset className="flex flex-col gap-4">
          <legend className="text-sm font-medium">
            Permissions{' '}
            <span className="font-mono text-xs text-ink-faint">({selected.size} selected)</span>
          </legend>
          {catalogue.isPending ? (
            <Spinner className="text-ink-faint" />
          ) : (
            areas.map(([area, permissions]) => (
              <div key={area} className="rounded-control border border-line">
                <p className="border-b border-line bg-paper px-3.5 py-2 font-mono text-xs tracking-wide text-ink-muted uppercase">
                  {area}
                </p>
                <div className="flex flex-wrap gap-x-5 gap-y-1 px-3.5 py-2">
                  {permissions.map((permission) => (
                    <label
                      key={permission}
                      className="flex min-h-11 cursor-pointer items-center gap-2.5"
                    >
                      <input
                        type="checkbox"
                        className="size-[18px] accent-accent disabled:opacity-40"
                        checked={selected.has(permission)}
                        disabled={!covers([permission])}
                        onChange={() => toggle(permission)}
                      />
                      <span className="font-mono text-sm">{permission.slice(area.length + 1)}</span>
                    </label>
                  ))}
                </div>
              </div>
            ))
          )}
        </fieldset>
      </div>
      <footer className="flex flex-col-reverse gap-2 border-t border-line px-5 pt-4 pb-[max(1rem,env(safe-area-inset-bottom))] sm:flex-row sm:justify-end sm:px-6">
        <Button variant="secondary" onClick={onDone}>
          Cancel
        </Button>
        <Button type="submit" busy={save.isPending}>
          {role ? 'Save changes' : 'Create role'}
        </Button>
      </footer>
    </form>
  );
}
