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
does not start Compose. An Owner invites colleagues from `Üyeler`; the invitee opens
`/?davet=<token>` while signed out, enters a name and password, and joins that Organization.

Copy `.env.example` to `.env` and export `Jwt__SigningKey` (at least 32 bytes) before
`dotnet run`. The API fails closed when the key is missing. The web app runs at
`http://localhost:5173`.
