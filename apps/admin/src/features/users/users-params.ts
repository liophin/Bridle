import { useCallback, useMemo } from 'react';
import { useSearchParams } from 'react-router';

export const userSorts = ['name', '-name', 'email', '-lastSignInAt', '-createdAt'] as const;
export type UsersSort = (typeof userSorts)[number];

export const userStatuses = ['all', 'active', 'inactive'] as const;
export type UserStatus = (typeof userStatuses)[number];

export interface UsersListParams {
  page: number;
  pageSize: number;
  search: string;
  sort: UsersSort;
  status: UserStatus;
}

export const PAGE_SIZE = 20;

/** List state lives in the URL, like every list (rule 28). */
export function parseUsersParams(search: URLSearchParams): UsersListParams {
  const page = Number(search.get('page'));
  const sort = search.get('sort');
  const status = search.get('status');
  return {
    page: Number.isInteger(page) && page > 0 ? page : 1,
    pageSize: PAGE_SIZE,
    search: (search.get('q') ?? '').slice(0, 100),
    sort: userSorts.includes(sort as UsersSort) ? (sort as UsersSort) : 'name',
    status: userStatuses.includes(status as UserStatus) ? (status as UserStatus) : 'all',
  };
}

export function serializeUsersParams(params: UsersListParams): URLSearchParams {
  const result = new URLSearchParams();
  if (params.search) result.set('q', params.search);
  if (params.status !== 'all') result.set('status', params.status);
  if (params.sort !== 'name') result.set('sort', params.sort);
  if (params.page > 1) result.set('page', String(params.page));
  return result;
}

export function useUsersParams() {
  const [searchParams, setSearchParams] = useSearchParams();
  const params = useMemo(() => parseUsersParams(searchParams), [searchParams]);
  const update = useCallback(
    (change: Partial<UsersListParams>) => {
      const next = { ...params, ...change, page: change.page ?? 1 };
      setSearchParams(serializeUsersParams(next), { replace: change.page === undefined });
    },
    [params, setSearchParams],
  );
  return [params, update] as const;
}
