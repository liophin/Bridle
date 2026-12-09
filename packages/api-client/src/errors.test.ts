import { describe, expect, it } from 'vitest';
import { ApiError, isApiError, networkError, toApiError } from './errors';

describe('toApiError', () => {
  it('reads the code, details and correlation id from an envelope', () => {
    const response = new Response(null, {
      status: 400,
      headers: { 'X-Correlation-Id': 'abc123' },
    });
    const error = toApiError(response, {
      success: false,
      data: null,
      error: {
        code: 'validation.failed',
        message: 'One or more fields are invalid.',
        details: { title: [{ code: 'validation.required', message: 'Required.' }] },
      },
    });

    expect(error.status).toBe(400);
    expect(error.code).toBe('validation.failed');
    expect(error.correlationId).toBe('abc123');
    expect(error.fieldErrors.title?.[0]?.code).toBe('validation.required');
  });

  it('falls back to a code from the status when the body is not an envelope', () => {
    const error = toApiError(
      new Response(null, { status: 429, headers: { 'Retry-After': '30' } }),
      'Too many',
    );

    expect(error.code).toBe('rate_limit.exceeded');
    expect(error.retryAfterSeconds).toBe(30);
  });

  it('reports no field errors for other codes', () => {
    const error = new ApiError({
      status: 404,
      code: 'notes.not_found',
      message: 'x',
      details: { a: 1 },
    });

    expect(error.fieldErrors).toEqual({});
  });
});

describe('networkError', () => {
  it('is an ApiError with status 0', () => {
    const error = networkError(new TypeError('Failed to fetch'));

    expect(isApiError(error)).toBe(true);
    expect(error.status).toBe(0);
    expect(error.code).toBe('network.unavailable');
  });
});
