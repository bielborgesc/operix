# Operix — frontend

React 18 + TypeScript (strict) + Vite + Tailwind + shadcn/ui. Talks to the ASP.NET API in `../backend`.

## Running

```bash
npm ci
npm run dev        # http://localhost:8080
```

The API URL comes from `VITE_API_URL` (default `http://localhost:5239`, the backend's dev port).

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
  pages/        one file per route
  components/   app components; ui/ holds the shadcn primitives in use
  hooks/        shared hooks
  lib/          axios client, API error helper, formatting and parsing (pt-BR)
  stores/       zustand stores (session and selected company)
  types/        API contracts
  test/         vitest tests and msw handlers
```

Money is typed in pt-BR (`1.234,56`) and parsed with `parsePtBR`; date-only values from the API are formatted with `formatDateOnly` so they never shift by time zone.
