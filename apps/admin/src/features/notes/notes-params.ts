import { useCallback, useMemo } from 'react';
import { useSearchParams } from 'react-router';

export const noteSorts = ['-createdAt', 'createdAt', '-updatedAt', 'title', '-title'] as const;
export type NotesSort = (typeof noteSorts)[number];

export const pinnedFilters = ['all', 'pinned', 'unpinned'] as const;
export type PinnedFilter = (typeof pinnedFilters)[number];

export interface NotesListParams {
  page: number;
  pageSize: number;
  search: string;
  sort: NotesSort;
  pinned: PinnedFilter;
}

export const PAGE_SIZE = 12;

/** Reads the list state from the URL, so a filtered page can be bookmarked, shared and restored with Back. */
export function parseNotesParams(search: URLSearchParams): NotesListParams {
  const page = Number(search.get('page'));
  const sort = search.get('sort');
  const pinned = search.get('pinned');
  return {
    page: Number.isInteger(page) && page > 0 ? page : 1,
    pageSize: PAGE_SIZE,
    search: (search.get('q') ?? '').slice(0, 100),
    sort: noteSorts.includes(sort as NotesSort) ? (sort as NotesSort) : '-createdAt',
    pinned: pinnedFilters.includes(pinned as PinnedFilter) ? (pinned as PinnedFilter) : 'all',
  };
}

/** Writes only what differs from the defaults, so URLs stay short. */
export function serializeNotesParams(params: NotesListParams): URLSearchParams {
  const result = new URLSearchParams();
  if (params.search) result.set('q', params.search);
  if (params.pinned !== 'all') result.set('pinned', params.pinned);
  if (params.sort !== '-createdAt') result.set('sort', params.sort);
  if (params.page > 1) result.set('page', String(params.page));
  return result;
}

export function useNotesParams() {
  const [searchParams, setSearchParams] = useSearchParams();
  const params = useMemo(() => parseNotesParams(searchParams), [searchParams]);

  /** Changing a filter returns to page 1; changing the page keeps the filters. */
  const update = useCallback(
    (change: Partial<NotesListParams>) => {
      const next = { ...params, ...change, page: change.page ?? 1 };
      setSearchParams(serializeNotesParams(next), { replace: change.page === undefined });
    },
    [params, setSearchParams],
  );

  return [params, update] as const;
}
