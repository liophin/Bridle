export { createApiClient, send, unwrap } from './client';
export type { ApiClient, ApiClientOptions, RefreshOutcome } from './client';
export { ApiError, isApiError } from './errors';
export type { FieldError } from './errors';
export { useSession } from './react';
export type {
  AuthSession,
  CurrentUser,
  SessionState,
  SessionStatus,
  SessionStore,
} from './session';
export type { components, paths } from './schema.gen';

import type { components } from './schema.gen';

/** DTO shortcuts, so screens never write `components['schemas'][...]`. */
export type NoteDto = components['schemas']['NoteDto'];
export type NoteRequest = components['schemas']['NoteRequest'];
export type PagedResult<T> = Omit<components['schemas']['PagedResultOfNoteDto'], 'items'> & {
  items: T[];
};
