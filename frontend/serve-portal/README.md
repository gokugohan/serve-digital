# SERVE Business Portal

Public web app for applicants: create an account, register a business, upload documents,
follow the application to a decision, fix anything SERVE sends back, and later renew or
change a registered business. SERVE staff use the separate back office (`../serve-backoffice`).

Built on the [TailAdmin](https://tailadmin.com) free Next.js template (MIT, see `LICENSE`),
sharing the back office's foundations: Next.js 16 · React 19 · Tailwind CSS v4 · next-intl ·
TanStack Query · openapi-fetch.

## Run locally

1. Start PostgreSQL and the API (`src/ServeDigital.Api`, http://localhost:5000).
2. `npm install`
3. `npm run dev` → http://localhost:3200

`/api/v1/*` is proxied to the API (`next.config.ts`; override with `SERVE_API_ORIGIN`).

## What applicants can do (enforced by the API, not just the UI)

| Action | Rule (see `ApplicantAccess` in the Application layer) |
|---|---|
| Create account | `POST /auth/register` — always the Applicant role, rate-limited |
| See applications | Only their own; internal review notes and assignments are removed |
| Edit name / type | Own application, Draft only |
| Upload documents | Own application, while Draft or Returned for correction |
| See / download documents | Only documents on their own applications |
| Renew / change a business | Only businesses created by their own approved registration |

## API types

`src/lib/api/schema.d.ts` is generated — run `npm run gen:api` (in either app) with the API running,
and copy it to the other app until a shared package exists.

## Checks

```
npm run typecheck
npm run lint
npm run build
```
