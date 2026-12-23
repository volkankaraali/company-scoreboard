# Company Scorecard

Multi-tenant SaaS for SMEs: quotes, jobs, collections, expenses, and targets in one
management view. Built with ANEW v2.5.0 — the rules are in AGENTS.md.

Domain brief (bootstrap input): `sirket-karnesi-domain-brief-v2.pdf`.

## Prerequisites

- .NET SDK 10
- Node.js 26
- Docker (full verification starts PostgreSQL 18 through Testcontainers)
- After `npm --prefix web ci`: `npx --prefix web playwright install chromium`
  (CI uses `npx --prefix web playwright install --with-deps chromium`)

On this Mac, `/bin/sh` is bash 3.2 and cannot parse `scripts/check`. Local proof is
`/bin/dash ./scripts/check` (`docs/testing.md`).

## Verify

```
/bin/dash ./scripts/check --fast
/bin/dash ./scripts/check
```

## Local run

```
docker compose up -d
dotnet run --project src/CompanyScorecard.Api
npm --prefix web run dev
```

The API listens on `http://localhost:5013`. Compose is for local run only; verification
does not start Compose.

Copy `.env.example` when you need a non-development JWT signing key. Development uses
the local key in `appsettings.Development.json`. The web app runs at
`http://localhost:5173`.
