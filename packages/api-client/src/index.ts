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

/** One page of a list, as every list endpoint returns it (`PagedResult<T>` in the API). */
export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages?: number;
}

/** Every schema in the OpenAPI document, by name: `Schemas['NoteDto']`. */
export type Schemas = components['schemas'];

// DTO shortcuts, so screens never write `Schemas[...]` inline. One block per feature: removing a feature removes
// its block.

// Notes (reference module)
export type NoteDto = Schemas['NoteDto'];
export type NoteRequest = Schemas['NoteRequest'];

// Users and roles
export type UserDto = Schemas['UserDto'];
export type RoleDto = Schemas['RoleDto'];
export type RoleRequest = Schemas['RoleRequest'];
