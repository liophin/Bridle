# apps/admin

Read the repository root `AGENTS.md` first. This file adds what is specific to the admin panel.

## Layout

```
src/main.tsx, App.tsx      Entry, routes (each feature lazy-loaded)
src/lib/                   api.ts (the one client and QueryClient), messages.ts (error code → text), format.ts
src/auth/                  LoginPage, RequireAuth (route guard), use-can (permission check for UI)
src/components/            AppShell, navigation.ts (the menu), Logo; ui/ holds the primitives (Button, Input, Field, Dialog, Spinner)
src/features/<area>/       One folder per feature: <area>-api.ts, <area>-params.ts, <entity>-form.ts, screens, __tests__/
src/index.css              Design tokens (colours, fonts, radii). Components use these, never raw colours.
e2e/                       Playwright smoke tests against a running stack
```

## Data flow

Screens never call the API client directly. Each feature's `*-api.ts` owns its query keys, `queryOptions` and
mutations; mutations invalidate the list keys and update the detail key. Calls go through
`unwrap(apiClient.http.GET('/api/...'))`, which is fully typed from the OpenAPI document and throws an `ApiError`
carrying the error `code`. Turn codes into text with `errorMessage` / `fieldMessage` from `lib/messages.ts`.

The access token lives in memory only; the refresh token is an HttpOnly cookie. `apiClient.restore()` runs at
start-up, and a 401 triggers one shared refresh and a retry. Nothing here touches `localStorage` except the
cross-tab refresh lock.

## UI rules

- Design at 390 px first, then check 1440 px. Dialogs are full-screen sheets on phones.
- Touch targets at least 44 px; every icon button has an `aria-label`.
- List filters, sort and page live in the URL (`useSearchParams`), not in component state.
- Forms: react-hook-form + a zod schema mirroring the API limits; API field errors land on the matching input.
- Gate controls with `useCan('<permission>')`. The API enforces permissions; the UI only hides what would fail.

## Before reporting completion

```bash
pnpm check
```

and open every changed screen at 390 px and 1440 px.
