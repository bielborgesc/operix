# Operix — frontend

React 18 + TypeScript (strict) + Vite + Tailwind + shadcn/ui. Talks to the ASP.NET API in `../backend`.

## Running

```bash
npm ci
npm run dev -- --port 5173   # with the local API: open http://localhost:5173
```

The API URL comes from `VITE_API_URL` (default `http://localhost:5239`, the backend's dev port).

Open the app at **`http://localhost:5173`**, not `http://127.0.0.1:5173`. The refresh cookie is
`SameSite=Strict`, and the browser only sends it when the page and the API share the same site
(`localhost`). From `127.0.0.1` the sign-in works, but every reload loses the session. Port 5173 is
also the origin the API accepts in development (CORS and the links it builds in invite and reset
e-mails). Without `--port`, Vite uses 8080, which the e2e tests use with the API mocked.

## Checks

```bash
npx tsc --noEmit -p tsconfig.app.json   # types
npm run lint                            # eslint
npm test                                # vitest (unit/component, API mocked with msw)
npm run test:e2e                        # playwright (API mocked per test)
```

## Layout

```
src/
  pages/              one file per route: state, queries and mutations of the screen
  features/<module>/  pieces of one module (ordens, orcamentos, clientes, financeiro, estoque, pdv):
                      components/ for its dialogs, lists and panels, plus its rules and form helpers
  components/         components shared by several modules; ui/ holds the shadcn primitives
  hooks/              shared hooks (useCamelCase.ts)
  lib/                axios client, API errors, masks, formatting and parsing (pt-BR)
  stores/             zustand stores: session (memory only), selected company, layout preferences
  types/              API contracts
  test/               vitest tests and msw handlers
```

Lists render a table from `md` up and cards below it; both are in the DOM and CSS shows one, so tests
query with `getAllBy...` or by role (hidden elements are left out of role queries in the browser).

The access token lives only in memory. On load the app asks `POST /api/auth/refresh` (HttpOnly cookie)
for the session, but only if `localStorage` holds the `operix-signed-in` marker (no token or user data;
set on sign-in, removed on sign-out), so public pages make no call that would answer 401. When the
session ends, the React Query cache is cleared (`lib/query-client.ts`). e2e tests stand in for the
cookie with `mockSession` in `e2e/helpers.ts`.

Money is typed in pt-BR (`1.234,56`) and parsed with `parsePtBR`; date-only values from the API are formatted with `formatDateOnly` so they never shift by time zone.
