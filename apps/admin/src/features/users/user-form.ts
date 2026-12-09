import { z } from 'zod';

/** Mirrors the API's limits (User.DisplayNameMaxLength, PasswordRules); the API stays the authority. */
export const PASSWORD_MIN_LENGTH = 10;

export const userFormSchema = (creating: boolean) =>
  z.object({
    email: creating ? z.email('Enter a valid email address.').max(256) : z.string(),
    displayName: z.string().trim().min(1, 'Enter a name.').max(100, 'Use at most 100 characters.'),
    password: creating
      ? z
          .string()
          .min(PASSWORD_MIN_LENGTH, `Use at least ${PASSWORD_MIN_LENGTH} characters.`)
          .max(128, 'Use at most 128 characters.')
      : z.string(),
    roleId: z.string().min(1, 'Choose a role.'),
  });

export type UserFormValues = z.infer<ReturnType<typeof userFormSchema>>;
