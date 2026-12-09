import { isApiError, type FieldError } from '@bridle/api-client';

/**
 * User-facing text for API error codes. The API's own messages are English and meant for logs; screens show
 * these. Add a line when a feature introduces a code; unknown codes fall back to a generic sentence.
 */
const errorMessages: Record<string, string> = {
  'auth.invalid_credentials': 'That email and password do not match an account.',
  'auth.invalid_refresh_token': 'Your session has ended. Sign in again.',
  'auth.unauthenticated': 'Sign in to continue.',
  'auth.forbidden': 'Your role does not allow this.',
  'notes.not_found': 'This note no longer exists. It may have been deleted.',
  'auth.wrong_current_password': 'The current password is not correct.',
  'users.not_found': 'This user no longer exists.',
  'users.duplicate_email': 'Another user already has this email address.',
  'users.role_not_found': 'The selected role no longer exists. Reload and choose another.',
  'users.role_exceeds_caller': 'You can only assign a role whose permissions you hold yourself.',
  'users.outranks_caller':
    'This user has permissions you do not hold, so you cannot change their account.',
  'roles.exceeds_caller': 'You can only grant, or edit roles with, permissions you hold yourself.',
  'users.cannot_deactivate_self': 'You cannot deactivate your own account.',
  'users.last_administrator':
    'This is the last active administrator. Make someone else an administrator first.',
  'roles.not_found': 'This role no longer exists.',
  'roles.duplicate_name': 'Another role already has this name.',
  'roles.system_role':
    'The Administrator role always holds every permission and cannot be changed.',
  'roles.in_use': 'Move the users of this role to another role first.',
  'conflict.concurrent_update': 'Someone else changed this record. Reload and try again.',
  'conflict.duplicate': 'A record like this already exists.',
  'rate_limit.exceeded': 'Too many attempts. Wait a minute and try again.',
  'network.unavailable': 'The server cannot be reached. Check your connection.',
  'validation.failed': 'Some fields need attention.',
  'server.error': 'Something went wrong on our side. Try again in a moment.',
};

export function errorMessage(error: unknown): string {
  if (isApiError(error)) {
    return errorMessages[error.code] ?? 'The request could not be completed.';
  }
  return 'Something went wrong. Try again.';
}

/** Text for one refused field, with the limits the API sends interpolated. */
export function fieldMessage(error: FieldError): string {
  const params = error.params ?? {};
  switch (error.code) {
    case 'validation.required':
      return 'Required.';
    case 'validation.max_length':
      return `Use at most ${params.max ?? ''} characters.`;
    case 'validation.min_length':
      return `Use at least ${params.min ?? ''} characters.`;
    case 'validation.email':
      return 'Enter a valid email address.';
    case 'validation.password_unchanged':
      return 'Choose a password different from the current one.';
    case 'validation.unknown_permission':
      return 'One of the permissions does not exist.';
    default:
      return 'This value is not valid.';
  }
}
