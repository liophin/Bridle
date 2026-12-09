import { send, unwrap, type NoteDto, type NoteRequest } from '@bridle/api-client';
import { keepPreviousData, queryOptions, useMutation, useQueryClient } from '@tanstack/react-query';
import { apiClient } from '@/lib/api';
import type { NotesListParams } from './notes-params';

/**
 * The data layer of the Notes feature: query keys, query options and mutations, in one file. Screens never call
 * the API client directly. A new feature copies this file and renames.
 */
export const noteKeys = {
  all: ['notes'] as const,
  lists: () => [...noteKeys.all, 'list'] as const,
  list: (params: NotesListParams) => [...noteKeys.lists(), params] as const,
  detail: (id: string) => [...noteKeys.all, 'detail', id] as const,
};

export function notesListQuery(params: NotesListParams) {
  return queryOptions({
    queryKey: noteKeys.list(params),
    queryFn: ({ signal }) =>
      unwrap(
        apiClient.http.GET('/api/notes', {
          params: {
            query: {
              page: params.page,
              pageSize: params.pageSize,
              search: params.search || undefined,
              sort: params.sort,
              isPinned: params.pinned === 'all' ? undefined : params.pinned === 'pinned',
            },
          },
          signal,
        }),
      ),
    // Keep the current page on screen while the next one loads, instead of flashing a spinner.
    placeholderData: keepPreviousData,
  });
}

export function useSaveNote() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, body }: { id: string | null; body: NoteRequest }) =>
      id
        ? unwrap(apiClient.http.PUT('/api/notes/{id}', { params: { path: { id } }, body }))
        : unwrap(apiClient.http.POST('/api/notes', { body })),
    onSuccess: (note: NoteDto) => {
      queryClient.setQueryData(noteKeys.detail(note.id), note);
      return queryClient.invalidateQueries({ queryKey: noteKeys.lists() });
    },
  });
}

export function useDeleteNote() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) =>
      send(apiClient.http.DELETE('/api/notes/{id}', { params: { path: { id } } })),
    onSuccess: (_, id) => {
      queryClient.removeQueries({ queryKey: noteKeys.detail(id) });
      return queryClient.invalidateQueries({ queryKey: noteKeys.lists() });
    },
  });
}
