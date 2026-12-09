import { zodResolver } from '@hookform/resolvers/zod';
import { isApiError, type UserDto } from '@bridle/api-client';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { useCovers } from '@/auth/use-can';
import { rolesQuery } from '@/features/roles/roles-api';
import { errorMessage, fieldMessage } from '@/lib/messages';
import { PASSWORD_MIN_LENGTH, userFormSchema, type UserFormValues } from './user-form';
import { useSaveUser } from './users-api';

interface UserDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** The user to edit, or null to create one. */
  user: UserDto | null;
}

export function UserDialog({ open, onOpenChange, user }: UserDialogProps) {
  return (
    <Dialog
      open={open}
      onOpenChange={onOpenChange}
      title={user ? 'Edit user' : 'New user'}
      description={
        user
          ? undefined
          : 'Share the initial password with the person directly; they can change it after signing in.'
      }
    >
      {open ? (
        <UserForm key={user?.id ?? 'new'} user={user} onDone={() => onOpenChange(false)} />
      ) : null}
    </Dialog>
  );
}

const FIELDS = ['email', 'displayName', 'password', 'roleId'] as const;

function UserForm({ user, onDone }: { user: UserDto | null; onDone: () => void }) {
  const creating = user === null;
  const roles = useQuery(rolesQuery());
  const covers = useCovers();
  const assignable = roles.data?.items.filter((role) => covers(role.permissions)) ?? [];
  const save = useSaveUser();
  const [failure, setFailure] = useState<string | null>(null);
  const form = useForm<UserFormValues>({
    resolver: zodResolver(userFormSchema(creating)),
    defaultValues: {
      email: user?.email ?? '',
      displayName: user?.displayName ?? '',
      password: '',
      roleId: user?.roleId ?? '',
    },
  });
  const { errors } = form.formState;

  const onSubmit = form.handleSubmit(async (values) => {
    setFailure(null);
    try {
      await save.mutateAsync({ id: user?.id ?? null, input: values });
      onDone();
    } catch (error) {
      const fields = isApiError(error) ? error.fieldErrors : {};
      for (const name of FIELDS) {
        const reason = fields[name]?.[0];
        if (reason) form.setError(name, { message: fieldMessage(reason) });
      }
      if (!FIELDS.some((name) => fields[name])) setFailure(errorMessage(error));
    }
  });

  return (
    <form onSubmit={onSubmit} noValidate className="flex min-h-0 flex-1 flex-col">
      <div className="flex min-h-0 flex-1 flex-col gap-5 overflow-y-auto px-5 py-5 sm:px-6">
        {failure ? (
          <p
            role="alert"
            className="rounded-control border border-danger/30 bg-danger-soft px-3.5 py-3 text-sm text-danger"
          >
            {failure}
          </p>
        ) : null}
        <Field
          id="user-email"
          label="Email"
          hint={
            creating
              ? 'Used to sign in. It cannot be changed later.'
              : 'The sign-in name cannot be changed.'
          }
          error={errors.email?.message}
        >
          <Input
            id="user-email"
            type="email"
            autoComplete="off"
            disabled={!creating}
            autoFocus={creating}
            aria-invalid={errors.email ? true : undefined}
            aria-describedby="user-email-help"
            {...form.register('email')}
          />
        </Field>
        <Field id="user-name" label="Name" error={errors.displayName?.message}>
          <Input
            id="user-name"
            autoFocus={!creating}
            maxLength={100}
            aria-invalid={errors.displayName ? true : undefined}
            aria-describedby="user-name-help"
            {...form.register('displayName')}
          />
        </Field>
        {creating ? (
          <Field
            id="user-password"
            label="Initial password"
            hint={`At least ${PASSWORD_MIN_LENGTH} characters.`}
            error={errors.password?.message}
          >
            <Input
              id="user-password"
              type="password"
              autoComplete="new-password"
              aria-invalid={errors.password ? true : undefined}
              aria-describedby="user-password-help"
              {...form.register('password')}
            />
          </Field>
        ) : null}
        <Field
          id="user-role"
          label="Role"
          hint="The role decides what this person can see and change."
          error={errors.roleId?.message}
        >
          <select
            id="user-role"
            className="h-11 w-full rounded-control border border-line-strong bg-surface px-3 text-[15px] aria-[invalid=true]:border-danger"
            aria-invalid={errors.roleId ? true : undefined}
            aria-describedby="user-role-help"
            {...form.register('roleId')}
          >
            <option value="">{roles.isPending ? 'Loading roles…' : 'Choose a role'}</option>
            {assignable.map((role) => (
              <option key={role.id} value={role.id}>
                {role.name}
              </option>
            ))}
          </select>
        </Field>
      </div>
      <footer className="flex flex-col-reverse gap-2 border-t border-line px-5 pt-4 pb-[max(1rem,env(safe-area-inset-bottom))] sm:flex-row sm:justify-end sm:px-6">
        <Button variant="secondary" onClick={onDone}>
          Cancel
        </Button>
        <Button type="submit" busy={save.isPending}>
          {creating ? 'Create user' : 'Save changes'}
        </Button>
      </footer>
    </form>
  );
}
