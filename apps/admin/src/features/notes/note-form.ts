import { z } from 'zod';

/** Mirrors the API's limits (Note.TitleMaxLength, Note.ContentMaxLength); the API stays the authority. */
export const noteFormSchema = z.object({
  title: z.string().trim().min(1, 'Give the note a title.').max(200, 'Use at most 200 characters.'),
  content: z.string().max(10_000, 'Use at most 10,000 characters.'),
  isPinned: z.boolean(),
});

export type NoteFormValues = z.infer<typeof noteFormSchema>;
