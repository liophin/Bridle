import { ApiError } from '@bridle/api-client';
import { describe, expect, it } from 'vitest';
import { errorMessage, fieldMessage } from '../messages';

describe('messages', () => {
  it('translates a known error code', () => {
    const error = new ApiError({
      status: 404,
      code: 'notes.not_found',
      message: 'The note does not exist.',
    });

    expect(errorMessage(error)).toMatch(/no longer exists/);
  });

  it('falls back for an unknown code and for non-API errors', () => {
    expect(errorMessage(new ApiError({ status: 400, code: 'new.code', message: 'x' }))).toMatch(
      /could not be completed/,
    );
    expect(errorMessage(new Error('boom'))).toMatch(/Something went wrong/);
  });

  it('interpolates field limits', () => {
    expect(fieldMessage({ code: 'validation.max_length', message: '', params: { max: 200 } })).toBe(
      'Use at most 200 characters.',
    );
  });
});
