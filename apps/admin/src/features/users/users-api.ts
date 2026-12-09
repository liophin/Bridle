import { unwrap } from '@bridle/api-client';
import { keepPreviousData, queryOptions, useMutation, useQueryClient } from '@tanstack/react-query';
import { apiClient } from '@/lib/api';
import { roleKeys } from '@/features/roles/roles-api';
import type { UsersListParams } from './users-params';

export const userKeys = {
  all: ['users'] as const,
  lists: () => [...userKeys.all, 'list'] as const,
  list: (params: UsersListParams) => [...userKeys.lists(), params] as const,
};

export function usersListQuery(params: UsersListParams) {
  return queryOptions({
    queryKey: userKeys.list(params),
    queryFn: ({ signal }) =>
      unwrap(
        apiClient.http.GET('/api/users', {
          params: {
            query: {
              page: params.page,
              pageSize: params.pageSize,
              search: params.search || undefined,
              sort: params.sort,
              isActive: params.status === 'all' ? undefined : params.status === 'active',
            },
          },
          signal,
        }),
      ),
    placeholderData: keepPreviousData,
  });
}

export interface UserInput {
  email: string;
  displayName: string;
  password: string;
  roleId: string;
}

/** Creates a user (no id) or updates the name and role of an existing one. */
export function useSaveUser() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, input }: { id: string | null; input: UserInput }) =>
      id
        ? unwrap(
            apiClient.http.PUT('/api/users/{id}', {
              params: { path: { id } },
              body: { displayName: input.displayName, roleId: input.roleId },
            }),
          )
        : unwrap(apiClient.http.POST('/api/users', { body: input })),
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: userKeys.lists() }),
        // Role lists show member counts.
        queryClient.invalidateQueries({ queryKey: roleKeys.all }),
      ]),
  });
}

export function useSetUserActive() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, isActive }: { id: string; isActive: boolean }) =>
      unwrap(
        apiClient.http.PUT('/api/users/{id}/active', {
          params: { path: { id } },
          body: { isActive },
        }),
      ),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: userKeys.lists() }),
  });
}
