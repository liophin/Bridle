/** One reason a field was refused, as the API reports it in `validation.failed` details. */
export interface FieldError {
  code: string;
  message: string;
  params?: Record<string, string | number>;
}

interface EnvelopeError {
  code: string;
  message: string;
  details?: unknown;
}

/**
 * A failed API call. `code` is the stable contract to branch on and to translate (`notes.not_found`);
 * `message` is English, meant for logs. `correlationId` matches the API's logs for this request.
 */
export class ApiError extends Error {
  readonly status: number;
  readonly code: string;
  readonly details: unknown;
  readonly correlationId: string | null;
  readonly retryAfterSeconds: number | null;

  constructor(init: {
    status: number;
    code: string;
    message: string;
    details?: unknown;
    correlationId?: string | null;
    retryAfterSeconds?: number | null;
  }) {
    super(init.message);
    this.name = 'ApiError';
    this.status = init.status;
    this.code = init.code;
    this.details = init.details ?? null;
    this.correlationId = init.correlationId ?? null;
    this.retryAfterSeconds = init.retryAfterSeconds ?? null;
  }

  /** The reasons a field was refused, keyed by the camelCase field path the API reports. */
  get fieldErrors(): Record<string, FieldError[]> {
    if (this.code !== 'validation.failed' || !this.details || typeof this.details !== 'object') {
      return {};
    }
    return this.details as Record<string, FieldError[]>;
  }
}

export function isApiError(error: unknown): error is ApiError {
  return error instanceof ApiError;
}

/** Builds an ApiError from a response and its parsed body, whatever shape the body has. */
export function toApiError(response: Response, body: unknown): ApiError {
  const envelopeError =
    body && typeof body === 'object' && 'error' in body
      ? ((body as { error: EnvelopeError | null }).error ?? null)
      : null;
  const retryAfter = Number(response.headers.get('Retry-After'));

  return new ApiError({
    status: response.status,
    code: envelopeError?.code ?? fallbackCode(response.status),
    message: envelopeError?.message ?? `Request failed with status ${response.status}.`,
    details: envelopeError?.details,
    correlationId: response.headers.get('X-Correlation-Id'),
    retryAfterSeconds: Number.isFinite(retryAfter) && retryAfter > 0 ? retryAfter : null,
  });
}

/** A transport failure (offline, DNS, aborted) gets a code too, so callers handle one error type. */
export function networkError(cause: unknown): ApiError {
  return new ApiError({
    status: 0,
    code: 'network.unavailable',
    message: cause instanceof Error ? cause.message : 'The network request failed.',
  });
}

function fallbackCode(status: number): string {
  if (status === 401) return 'auth.unauthenticated';
  if (status === 403) return 'auth.forbidden';
  if (status === 404) return 'route.not_found';
  if (status === 429) return 'rate_limit.exceeded';
  return status >= 500 ? 'server.error' : 'http.error';
}
