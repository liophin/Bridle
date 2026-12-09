import { send, unwrap, type RoleRequest } from '@bridle/api-client';
import { queryOptions, useMutation, useQueryClient } from '@tanstack/react-query';
import { apiClient } from '@/lib/api';

export const roleKeys = {
  all: ['roles'] as const,
  list: () => [...roleKeys.all, 'list'] as const,
  permissions: () => [...roleKeys.all, 'permissions'] as const,
};

/** Roles are few: one request with the largest page returns them all. */
export function rolesQuery() {
  return queryOptions({
    queryKey: roleKeys.list(),
    queryFn: ({ signal }) =>
      unwrap(apiClient.http.GET('/api/roles', { params: { query: { pageSize: 100 } }, signal })),
  });
}

export function permissionsQuery() {
  return queryOptions({
    queryKey: roleKeys.permissions(),
    queryFn: ({ signal }) => unwrap(apiClient.http.GET('/api/roles/permissions', { signal })),
    staleTime: Infinity,
  });
}

export function useSaveRole() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, body }: { id: string | null; body: RoleRequest }) =>
      id
        ? unwrap(apiClient.http.PUT('/api/roles/{id}', { params: { path: { id } }, body }))
        : unwrap(apiClient.http.POST('/api/roles', { body })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: roleKeys.list() }),
  });
}

export function useDeleteRole() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) =>
      send(apiClient.http.DELETE('/api/roles/{id}', { params: { path: { id } } })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: roleKeys.list() }),
  });
}

/** `notes.read` → `notes`: the area a permission belongs to, for grouping in the editor. */
export function permissionArea(permission: string): string {
  return permission.split('.')[0] ?? permission;
}
