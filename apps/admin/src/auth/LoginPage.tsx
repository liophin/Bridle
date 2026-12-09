import { zodResolver } from '@hookform/resolvers/zod';
import { useSession } from '@bridle/api-client';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Navigate, useLocation, useNavigate } from 'react-router';
import { z } from 'zod';
import { Button } from '@/components/ui/button';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { Logo } from '@/components/Logo';
import { apiClient } from '@/lib/api';
import { errorMessage } from '@/lib/messages';

const schema = z.object({
  email: z.email('Enter a valid email address.'),
  password: z.string().min(1, 'Enter your password.'),
});

type LoginForm = z.infer<typeof schema>;

/** The files one feature is made of, from the database to the screen. */
const slice = [
  ['Entity', 'Domain/Notes/Note.cs'],
  ['Command', 'Features/Notes/Commands/CreateNote'],
  ['Validator', 'CreateNoteCommandValidator.cs'],
  ['Endpoint', 'Controllers/NotesController.cs'],
  ['Client', 'api-client/src/schema.gen.ts'],
  ['Screen', 'features/notes/NotesPage.tsx'],
] as const;

export function LoginPage() {
  const session = useSession(apiClient.session);
  const navigate = useNavigate();
  const location = useLocation();
  const [failure, setFailure] = useState<string | null>(null);
  const form = useForm<LoginForm>({
    resolver: zodResolver(schema),
    defaultValues: { email: '', password: '' },
  });
  const { errors, isSubmitting } = form.formState;
  const from = (location.state as { from?: string } | null)?.from ?? '/notes';

  if (session.status === 'authenticated') {
    return <Navigate to={from} replace />;
  }

  const onSubmit = form.handleSubmit(async ({ email, password }) => {
    setFailure(null);
    try {
      await apiClient.signIn(email, password);
      await navigate(from, { replace: true });
    } catch (error) {
      setFailure(errorMessage(error));
    }
  });

  return (
    <main className="grid min-h-dvh lg:grid-cols-[minmax(0,1fr)_minmax(0,1.1fr)]">
      <section className="flex flex-col px-6 pt-[max(2rem,env(safe-area-inset-top))] pb-10 sm:px-12 lg:px-16">
        <Logo />
        <div className="my-auto w-full max-w-sm pt-14 pb-8">
          <h1 className="text-[28px] leading-tight font-semibold tracking-tight">Sign in</h1>
          <p className="mt-2 text-ink-muted">
            Use the administrator account configured for this environment.
          </p>

          <form className="mt-8 flex flex-col gap-5" onSubmit={onSubmit} noValidate>
            {failure ? (
              <p
                role="alert"
                className="rounded-control border border-danger/30 bg-danger-soft px-3.5 py-3 text-sm text-danger"
              >
                {failure}
              </p>
            ) : null}
            <Field id="email" label="Email" error={errors.email?.message}>
              <Input
                id="email"
                type="email"
                autoComplete="username"
                autoFocus
                aria-invalid={errors.email ? true : undefined}
                aria-describedby="email-help"
                {...form.register('email')}
              />
            </Field>
            <Field id="password" label="Password" error={errors.password?.message}>
              <Input
                id="password"
                type="password"
                autoComplete="current-password"
                aria-invalid={errors.password ? true : undefined}
                aria-describedby="password-help"
                {...form.register('password')}
              />
            </Field>
            <Button type="submit" busy={isSubmitting} className="mt-2 w-full">
              Sign in
            </Button>
          </form>
        </div>
        <p className="font-mono text-xs text-ink-faint">Bridle admin</p>
      </section>

      <aside className="relative hidden overflow-hidden border-l border-line bg-ink text-paper lg:flex lg:flex-col lg:justify-between lg:p-16">
        <ol className="relative flex flex-col font-mono text-[13px]">
          {slice.map(([layer, path], index) => (
            <li
              key={layer}
              className="flex items-baseline gap-5 border-b border-paper/10 py-3.5 first:border-t"
            >
              <span className="w-6 text-accent">{String(index + 1).padStart(2, '0')}</span>
              <span className="w-24 text-paper">{layer}</span>
              <span className="truncate text-paper/45">{path}</span>
            </li>
          ))}
        </ol>
        <div className="relative max-w-md">
          <p className="font-mono text-xs tracking-[0.2em] text-accent uppercase">
            Reference module
          </p>
          <p className="mt-4 text-[30px] leading-[1.2] font-semibold">
            Every feature starts from Notes: one slice, end to end.
          </p>
          <p className="mt-5 text-paper/65">
            The next feature is a copy of these six files, not a guess. Agents follow the same path.
          </p>
        </div>
      </aside>
    </main>
  );
}
