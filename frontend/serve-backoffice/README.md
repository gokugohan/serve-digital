# SERVE Back Office

Staff web app for SERVE officers, supervisors and administrators: work through applications
(new registrations, amendments, renewals), maintain the business register, manage documents,
and run reports. Applicants use the separate applicant portal.

Built on the [TailAdmin](https://tailadmin.com) free Next.js template (MIT, see `LICENSE`):
Next.js 16 · React 19 · Tailwind CSS v4 · next-intl · TanStack Query · openapi-fetch.

## Run locally

1. Start PostgreSQL and the API (`src/ServeDigital.Api`, listens on http://localhost:5000).
2. `npm install`
3. `npm run dev` → http://localhost:3100

The app proxies `/api/v1/*` to the API (see `next.config.ts`), so the API's HttpOnly
session cookie works same-origin. Point it elsewhere with `SERVE_API_ORIGIN`.

## Registering a business at the counter

Applicants currently come to a SERVE office. Officers register them end to end in the back office:

1. **New registration** (sidebar) opens a wizard: applicant → business and registered address
   (with a live duplicate-name check) → activities (one primary) → owners & representatives → review.
2. **Create application** saves a draft (`POST /registration-cases/intake`, `IntakeChannel = Counter`).
3. On the application page, attach documents, then **Submit application**. The API refuses to submit
   a counter application until applicant, address, a primary activity and at least one person are present.
4. Process as usual: completeness check → review → decision.
5. On approval the business record is created with the registered address, activities and
   representatives from the application.

Drafts and returned applications can be changed via **Edit application** (`PUT .../application`).
Municipality, ID-document and role lists in `src/lib/domain.ts` are provisional reference data.

## API types

`src/lib/api/schema.d.ts` is generated from the API's OpenAPI document — never edit it by hand.
After changing an API endpoint or DTO, with the API running:

```
npm run gen:api
```

A wrong endpoint, parameter or field name then fails `npm run typecheck`.

## Where things live

| Path | What |
|---|---|
| `src/app/[locale]/(admin)/` | Screens: overview, applications, register, documents, reports, notifications |
| `src/components/applications/` | Stage tracker, workflow action panel, history timeline |
| `src/components/common/` | Page header, cards, badges, tables, dialogs, toasts |
| `src/lib/api/` | Typed API client and generated schema |
| `src/lib/queries.ts` | Data hooks (TanStack Query) and cache invalidation |
| `src/lib/domain.ts` | Status/type vocabularies and role permissions (mirrors backend policies) |
| `src/messages/en.json` | All UI text. Add `tet.json` / `pt.json` and list them in `src/i18n/` to translate |

## Checks

```
npm run typecheck
npm run lint
npm run build
```
