import { createApiClient, isApiError } from '@bridle/api-client';
import { QueryClient } from '@tanstack/react-query';

export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      refetchOnWindowFocus: false,
      // A 4xx is an answer, not a hiccup: retrying it only delays the message.
      retry: (failures, error) =>
        failures < 2 && !(isApiError(error) && error.status >= 400 && error.status < 500),
    },
  },
});

/**
 * The one API client. Requests go to the page's own origin (`/api/...`); the Vite proxy or nginx forwards them,
 * so there is no CORS and the refresh cookie stays first-party.
 */
export const apiClient = createApiClient({
  baseUrl: globalThis.location?.origin ?? '',
  // A refused refresh ends the session: drop every cached response that belonged to it.
  onSessionEnded: () => queryClient.clear(),
});
