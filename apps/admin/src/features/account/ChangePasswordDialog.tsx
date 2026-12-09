import { zodResolver } from '@hookform/resolvers/zod';
import { isApiError, unwrap } from '@bridle/api-client';
import { useMutation } from '@tanstack/react-query';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { PASSWORD_MIN_LENGTH } from '@/features/users/user-form';
import { apiClient } from '@/lib/api';
import { errorMessage, fieldMessage } from '@/lib/messages';

const schema = z
  .object({
    currentPassword: z.string().min(1, 'Enter your current password.'),
    newPassword: z
      .string()
      .min(PASSWORD_MIN_LENGTH, `Use at least ${PASSWORD_MIN_LENGTH} characters.`)
      .max(128),
    confirmPassword: z.string(),
  })
  .refine((values) => values.newPassword === values.confirmPassword, {
    path: ['confirmPassword'],
    message: 'The passwords do not match.',
  });

type Values = z.infer<typeof schema>;

export function ChangePasswordDialog({
  open,
  onOpenChange,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
}) {
  return (
    <Dialog
      open={open}
      onOpenChange={onOpenChange}
      title="Change password"
      description="You stay signed in here; every other device is signed out."
    >
      {open ? <PasswordForm onDone={() => onOpenChange(false)} /> : null}
    </Dialog>
  );
}

function PasswordForm({ onDone }: { onDone: () => void }) {
  const [failure, setFailure] = useState<string | null>(null);
  const form = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { currentPassword: '', newPassword: '', confirmPassword: '' },
  });
  const { errors } = form.formState;
  const change = useMutation({
    mutationFn: (values: Values) =>
      unwrap(
        apiClient.http.POST('/api/auth/password', {
          body: { currentPassword: values.currentPassword, newPassword: values.newPassword },
        }),
      ),
    // The old access token stopped working; the response is the new session for this browser.
    onSuccess: (session) => apiClient.session.set(session),
  });

  const onSubmit = form.handleSubmit(async (values) => {
    setFailure(null);
    try {
      await change.mutateAsync(values);
      onDone();
    } catch (error) {
      if (isApiError(error) && error.code === 'auth.wrong_current_password') {
        form.setError('currentPassword', { message: errorMessage(error) });
        return;
      }
      const reason = isApiError(error) ? error.fieldErrors.newPassword?.[0] : undefined;
      if (reason) form.setError('newPassword', { message: fieldMessage(reason) });
      else setFailure(errorMessage(error));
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
          id="current-password"
          label="Current password"
          error={errors.currentPassword?.message}
        >
          <Input
            id="current-password"
            type="password"
            autoComplete="current-password"
            autoFocus
            aria-invalid={errors.currentPassword ? true : undefined}
            aria-describedby="current-password-help"
            {...form.register('currentPassword')}
          />
        </Field>
        <Field
          id="new-password"
          label="New password"
          hint={`At least ${PASSWORD_MIN_LENGTH} characters. A short sentence works well.`}
          error={errors.newPassword?.message}
        >
          <Input
            id="new-password"
            type="password"
            autoComplete="new-password"
            aria-invalid={errors.newPassword ? true : undefined}
            aria-describedby="new-password-help"
            {...form.register('newPassword')}
          />
        </Field>
        <Field
          id="confirm-password"
          label="Repeat the new password"
          error={errors.confirmPassword?.message}
        >
          <Input
            id="confirm-password"
            type="password"
            autoComplete="new-password"
            aria-invalid={errors.confirmPassword ? true : undefined}
            aria-describedby="confirm-password-help"
            {...form.register('confirmPassword')}
          />
        </Field>
      </div>
      <footer className="flex flex-col-reverse gap-2 border-t border-line px-5 pt-4 pb-[max(1rem,env(safe-area-inset-bottom))] sm:flex-row sm:justify-end sm:px-6">
        <Button variant="secondary" onClick={onDone}>
          Cancel
        </Button>
        <Button type="submit" busy={change.isPending}>
          Change password
        </Button>
      </footer>
    </form>
  );
}
