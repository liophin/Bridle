import type { NoteDto } from '@bridle/api-client';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { errorMessage } from '@/lib/messages';
import { useDeleteNote } from './notes-api';

export function DeleteNoteDialog({ note, onClose }: { note: NoteDto | null; onClose: () => void }) {
  const remove = useDeleteNote();

  const confirm = async () => {
    if (!note) return;
    try {
      await remove.mutateAsync(note.id);
      onClose();
    } catch {
      // The error is shown below; the dialog stays open so the user can retry or cancel.
    }
  };

  return (
    <Dialog
      size="compact"
      open={note !== null}
      onOpenChange={(open) => {
        if (!open) {
          remove.reset();
          onClose();
        }
      }}
      title="Delete this note?"
      description={
        note
          ? `“${note.title}” will disappear from the list. It stays in the audit log.`
          : undefined
      }
    >
      <div className="flex flex-col gap-4 px-5 py-5 sm:px-6">
        {remove.isError ? (
          <p role="alert" className="text-sm text-danger">
            {errorMessage(remove.error)}
          </p>
        ) : null}
        <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
          <Button variant="secondary" onClick={onClose}>
            Keep it
          </Button>
          <Button variant="danger" busy={remove.isPending} onClick={confirm}>
            Delete
          </Button>
        </div>
      </div>
    </Dialog>
  );
}
