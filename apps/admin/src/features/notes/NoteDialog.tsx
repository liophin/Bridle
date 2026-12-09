import { zodResolver } from '@hookform/resolvers/zod';
import { isApiError, type NoteDto } from '@bridle/api-client';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input, Textarea } from '@/components/ui/input';
import { errorMessage, fieldMessage } from '@/lib/messages';
import { noteFormSchema, type NoteFormValues } from './note-form';
import { useSaveNote } from './notes-api';

interface NoteDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** The note to edit, or null to create one. */
  note: NoteDto | null;
}

export function NoteDialog({ open, onOpenChange, note }: NoteDialogProps) {
  return (
    <Dialog
      open={open}
      onOpenChange={onOpenChange}
      title={note ? 'Edit note' : 'New note'}
      description={
        note ? undefined : 'Notes are visible to everyone with access to this workspace.'
      }
    >
      {/* Keyed by note, so switching notes resets the form instead of syncing it in an effect. */}
      {open ? (
        <NoteForm key={note?.id ?? 'new'} note={note} onDone={() => onOpenChange(false)} />
      ) : null}
    </Dialog>
  );
}

function NoteForm({ note, onDone }: { note: NoteDto | null; onDone: () => void }) {
  const save = useSaveNote();
  const [failure, setFailure] = useState<string | null>(null);
  const form = useForm<NoteFormValues>({
    resolver: zodResolver(noteFormSchema),
    defaultValues: {
      title: note?.title ?? '',
      content: note?.content ?? '',
      isPinned: note?.isPinned ?? false,
    },
  });
  const { errors } = form.formState;

  const onSubmit = form.handleSubmit(async (values) => {
    setFailure(null);
    try {
      await save.mutateAsync({
        id: note?.id ?? null,
        body: {
          title: values.title,
          content: values.content.trim() || null,
          isPinned: values.isPinned,
        },
      });
      onDone();
    } catch (error) {
      // The API's per-field reasons land on the matching inputs; anything else goes in the banner.
      const fields = isApiError(error) ? error.fieldErrors : {};
      for (const [field, reasons] of Object.entries(fields)) {
        if ((field === 'title' || field === 'content') && reasons[0]) {
          form.setError(field, { message: fieldMessage(reasons[0]) });
        }
      }
      if (Object.keys(fields).length === 0) setFailure(errorMessage(error));
    }
  });

  return (
    <form onSubmit={onSubmit} noValidate className="flex min-h-0 flex-1 flex-col">
      <div className="flex min-h-0 flex-1 flex-col gap-5 overflow-y-auto px-5 py-5 sm:px-6">
        {failure ? (
          <p
            role="alert"
            className="rounded-control border border-danger/30 bg-danger-soft px-3.5 py-3 text-sm text-danger"
          >
            {failure}
          </p>
        ) : null}
        <Field id="note-title" label="Title" error={errors.title?.message}>
          <Input
            id="note-title"
            autoFocus
            maxLength={200}
            aria-invalid={errors.title ? true : undefined}
            aria-describedby="note-title-help"
            {...form.register('title')}
          />
        </Field>
        <Field
          id="note-content"
          label="Content"
          hint="Plain text. Line breaks are kept."
          error={errors.content?.message}
        >
          <Textarea
            id="note-content"
            rows={9}
            aria-invalid={errors.content ? true : undefined}
            aria-describedby="note-content-help"
            {...form.register('content')}
          />
        </Field>
        <label className="flex min-h-11 cursor-pointer items-start gap-3 rounded-control border border-line bg-paper px-3.5 py-2.5">
          <input
            type="checkbox"
            className="mt-0.5 size-[18px] shrink-0 accent-accent"
            {...form.register('isPinned')}
          />
          <span className="flex flex-col">
            <span className="text-[15px] font-medium">Pin to the top</span>
            <span className="text-sm text-ink-faint">
              Pinned notes stay above the rest, whatever the sort order.
            </span>
          </span>
        </label>
      </div>
      <footer className="flex flex-col-reverse gap-2 border-t border-line px-5 pt-4 pb-[max(1rem,env(safe-area-inset-bottom))] sm:flex-row sm:justify-end sm:px-6">
        <Button variant="secondary" onClick={onDone}>
          Cancel
        </Button>
        <Button type="submit" busy={save.isPending}>
          {note ? 'Save changes' : 'Create note'}
        </Button>
      </footer>
    </form>
  );
}
