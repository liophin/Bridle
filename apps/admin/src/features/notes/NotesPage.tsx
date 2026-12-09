import type { NoteDto } from '@bridle/api-client';
import { useQuery } from '@tanstack/react-query';
import { ChevronLeft, ChevronRight, Pencil, Pin, Plus, Search, Trash2 } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useCan } from '@/auth/use-can';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Spinner } from '@/components/ui/spinner';
import { cn } from '@/lib/cn';
import { formatDateTime, formatRelative } from '@/lib/format';
import { errorMessage } from '@/lib/messages';
import { DeleteNoteDialog } from './DeleteNoteDialog';
import { NoteDialog } from './NoteDialog';
import { notesListQuery } from './notes-api';
import { useNotesParams, type NotesSort, type PinnedFilter } from './notes-params';

const sortLabels: Record<NotesSort, string> = {
  '-createdAt': 'Newest first',
  createdAt: 'Oldest first',
  '-updatedAt': 'Recently edited',
  title: 'Title A–Z',
  '-title': 'Title Z–A',
};

const pinnedLabels: Record<PinnedFilter, string> = {
  all: 'All',
  pinned: 'Pinned',
  unpinned: 'Unpinned',
};

export default function NotesPage() {
  const [params, update] = useNotesParams();
  const notes = useQuery(notesListQuery(params));
  const canWrite = useCan('notes.write');
  const canDelete = useCan('notes.delete');
  const [editing, setEditing] = useState<{ note: NoteDto | null } | null>(null);
  const [deleting, setDeleting] = useState<NoteDto | null>(null);
  const [draft, setDraft] = useState(params.search);

  // The search box writes to the URL once typing pauses; the URL is the source of truth for the query.
  useEffect(() => {
    if (draft === params.search) return;
    const timer = setTimeout(() => update({ search: draft.trim() }), 300);
    return () => clearTimeout(timer);
  }, [draft, params.search, update]);

  const page = notes.data;
  const filtered = params.search !== '' || params.pinned !== 'all';

  return (
    <div className="mx-auto max-w-5xl">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-[28px] leading-tight font-semibold tracking-tight">Notes</h1>
          <p className="mt-1 text-ink-muted">
            {page ? `${page.totalCount} ${page.totalCount === 1 ? 'note' : 'notes'}` : 'Loading…'}
            {notes.isFetching && page ? (
              <Spinner className="ml-2 size-3.5 align-[-2px] text-ink-faint" />
            ) : null}
          </p>
        </div>
        {canWrite ? (
          <Button onClick={() => setEditing({ note: null })}>
            <Plus className="size-[18px]" aria-hidden />
            New note
          </Button>
        ) : null}
      </header>

      <div className="mt-7 flex flex-col gap-3 sm:flex-row sm:items-center">
        <div className="relative flex-1">
          <Search
            className="pointer-events-none absolute top-1/2 left-3.5 size-[18px] -translate-y-1/2 text-ink-faint"
            aria-hidden
          />
          <Input
            type="search"
            value={draft}
            onChange={(event) => setDraft(event.target.value)}
            placeholder="Search titles and content"
            aria-label="Search notes"
            className="pl-10"
            maxLength={100}
          />
        </div>
        <div className="flex flex-wrap gap-3">
          <div
            role="radiogroup"
            aria-label="Pinned filter"
            className="flex h-11 min-w-[220px] flex-1 rounded-control border border-line-strong bg-surface p-1 sm:flex-none"
          >
            {(Object.keys(pinnedLabels) as PinnedFilter[]).map((value) => (
              <button
                key={value}
                type="button"
                role="radio"
                aria-checked={params.pinned === value}
                onClick={() => update({ pinned: value })}
                className={cn(
                  'flex-1 rounded-[7px] px-3 text-sm font-medium transition-colors sm:flex-none',
                  params.pinned === value ? 'bg-ink text-paper' : 'text-ink-muted hover:text-ink',
                )}
              >
                {pinnedLabels[value]}
              </button>
            ))}
          </div>
          <select
            value={params.sort}
            onChange={(event) => update({ sort: event.target.value as NotesSort })}
            aria-label="Sort notes"
            className="h-11 min-w-[150px] flex-1 rounded-control border border-line-strong bg-surface pr-8 pl-3 text-sm font-medium sm:flex-none"
          >
            {(Object.keys(sortLabels) as NotesSort[]).map((value) => (
              <option key={value} value={value}>
                {sortLabels[value]}
              </option>
            ))}
          </select>
        </div>
      </div>

      <section aria-label="Notes" className="mt-6">
        {notes.isPending ? (
          <ListSkeleton />
        ) : notes.isError ? (
          <div
            role="alert"
            className="rounded-panel border border-danger/30 bg-danger-soft px-5 py-6"
          >
            <p className="font-medium text-danger">{errorMessage(notes.error)}</p>
            <Button variant="secondary" size="sm" className="mt-4" onClick={() => notes.refetch()}>
              Try again
            </Button>
          </div>
        ) : page && page.items.length === 0 ? (
          <EmptyState
            filtered={filtered}
            canWrite={canWrite}
            onCreate={() => setEditing({ note: null })}
          />
        ) : page ? (
          <ul className="divide-y divide-line overflow-hidden rounded-panel border border-line bg-surface">
            {page.items.map((note) => (
              <NoteRow
                key={note.id}
                note={note}
                onEdit={canWrite ? () => setEditing({ note }) : undefined}
                onDelete={canDelete ? () => setDeleting(note) : undefined}
              />
            ))}
          </ul>
        ) : null}
      </section>

      {page && (page.totalPages ?? 0) > 1 ? (
        <nav aria-label="Pagination" className="mt-5 flex items-center justify-between gap-4">
          <p className="font-mono text-xs text-ink-faint">
            Page {page.page} of {page.totalPages}
          </p>
          <div className="flex gap-2">
            <Button
              variant="secondary"
              size="sm"
              disabled={page.page <= 1}
              onClick={() => update({ page: page.page - 1 })}
            >
              <ChevronLeft className="size-4" aria-hidden />
              Previous
            </Button>
            <Button
              variant="secondary"
              size="sm"
              disabled={page.page >= (page.totalPages ?? 1)}
              onClick={() => update({ page: page.page + 1 })}
            >
              Next
              <ChevronRight className="size-4" aria-hidden />
            </Button>
          </div>
        </nav>
      ) : null}

      <NoteDialog
        open={editing !== null}
        onOpenChange={(open) => !open && setEditing(null)}
        note={editing?.note ?? null}
      />
      <DeleteNoteDialog note={deleting} onClose={() => setDeleting(null)} />
    </div>
  );
}

function NoteRow({
  note,
  onEdit,
  onDelete,
}: {
  note: NoteDto;
  onEdit?: () => void;
  onDelete?: () => void;
}) {
  const changedAt = note.updatedAt ?? note.createdAt;
  return (
    <li className="group flex gap-4 px-4 py-4 sm:px-5">
      <div className="min-w-0 flex-1">
        <div className="flex flex-wrap items-center gap-x-2.5 gap-y-1">
          <h2 className="line-clamp-2 text-[16px] font-semibold break-words">{note.title}</h2>
          {note.isPinned ? (
            <span className="inline-flex shrink-0 items-center gap-1 rounded-full bg-accent-soft px-2 py-0.5 font-mono text-[11px] font-medium tracking-wide text-accent-strong uppercase">
              <Pin className="size-3" aria-hidden />
              Pinned
            </span>
          ) : null}
        </div>
        {note.content ? (
          <p className="mt-1 line-clamp-2 text-[15px] text-ink-muted">{note.content}</p>
        ) : null}
        <p className="mt-2 font-mono text-xs text-ink-faint">
          <time dateTime={changedAt} title={formatDateTime(changedAt)}>
            {note.updatedAt ? 'Edited' : 'Created'} {formatRelative(changedAt)}
          </time>
        </p>
      </div>
      {onEdit || onDelete ? (
        <div className="flex shrink-0 items-start gap-1 sm:opacity-70 sm:transition-opacity sm:group-hover:opacity-100">
          {onEdit ? (
            <button
              type="button"
              onClick={onEdit}
              className="grid size-11 place-items-center rounded-control text-ink-muted hover:bg-sunken hover:text-ink"
              aria-label={`Edit ${note.title}`}
            >
              <Pencil className="size-[18px]" />
            </button>
          ) : null}
          {onDelete ? (
            <button
              type="button"
              onClick={onDelete}
              className="grid size-11 place-items-center rounded-control text-ink-muted hover:bg-danger-soft hover:text-danger"
              aria-label={`Delete ${note.title}`}
            >
              <Trash2 className="size-[18px]" />
            </button>
          ) : null}
        </div>
      ) : null}
    </li>
  );
}

function EmptyState({
  filtered,
  canWrite,
  onCreate,
}: {
  filtered: boolean;
  canWrite: boolean;
  onCreate: () => void;
}) {
  return (
    <div className="rounded-panel border border-dashed border-line-strong px-6 py-14 text-center">
      <p className="text-lg font-semibold">{filtered ? 'No notes match' : 'No notes yet'}</p>
      <p className="mx-auto mt-2 max-w-sm text-ink-muted">
        {filtered
          ? 'Try a shorter search, or switch the filter back to All.'
          : 'Notes is the reference module: create one to see the whole slice, from form to audit log, at work.'}
      </p>
      {!filtered && canWrite ? (
        <Button className="mt-6" onClick={onCreate}>
          <Plus className="size-[18px]" aria-hidden />
          Write the first note
        </Button>
      ) : null}
    </div>
  );
}

function ListSkeleton() {
  return (
    <ul
      aria-hidden
      className="divide-y divide-line overflow-hidden rounded-panel border border-line bg-surface"
    >
      {[0, 1, 2, 3].map((row) => (
        <li key={row} className="px-5 py-5">
          <div className="h-4 w-1/3 animate-pulse rounded bg-sunken" />
          <div className="mt-3 h-3 w-2/3 animate-pulse rounded bg-sunken" />
        </li>
      ))}
    </ul>
  );
}
