import { describe, expect, it } from 'vitest';
import { noteFormSchema } from '../note-form';
import { parseNotesParams, serializeNotesParams } from '../notes-params';

describe('notes list params', () => {
  it('falls back to defaults for missing or invalid values', () => {
    const params = parseNotesParams(new URLSearchParams('page=-2&sort=drop&pinned=maybe'));

    expect(params).toMatchObject({ page: 1, sort: '-createdAt', pinned: 'all', search: '' });
  });

  it('round-trips through the URL and omits defaults', () => {
    const params = parseNotesParams(new URLSearchParams('q=milk&pinned=pinned&sort=title&page=3'));

    expect(params).toMatchObject({ search: 'milk', pinned: 'pinned', sort: 'title', page: 3 });
    expect(serializeNotesParams(params).toString()).toBe('q=milk&pinned=pinned&sort=title&page=3');
    expect(
      serializeNotesParams({
        ...params,
        search: '',
        pinned: 'all',
        sort: '-createdAt',
        page: 1,
      }).toString(),
    ).toBe('');
  });
});

describe('note form', () => {
  it('requires a title and trims it', () => {
    expect(noteFormSchema.safeParse({ title: '   ', content: '', isPinned: false }).success).toBe(
      false,
    );
    expect(noteFormSchema.parse({ title: ' Hi ', content: '', isPinned: false }).title).toBe('Hi');
  });
});
