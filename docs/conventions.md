# Conventions

Decided at bootstrap, 2026-12-23. Only rules that tooling or review can enforce belong here.

## Language

- Chat language (interviews, sessions): Turkish
- Document language (docs/, specs, plans, ADRs, review and verify reports): English
- Always English (protocol, not prose): ANEW core files, template headings and field labels,
  `Status:` values (Draft / Approved / In progress / Shipped), `Approved by / on:`, `Source:`,
  `Lane:` and its value `bug`.
- Code identifiers, branch names, commit messages: English
- Product UI copy: Turkish
- Agent messages (handoff summaries, refusals, `Next:` lines): Turkish; command names, file
  paths and protocol fields verbatim.

## Language & framework versions

- Backend: C# on .NET 10 LTS (SDK 10.0.x, TFM `net10.0`), ASP.NET Core, EF Core 10
- Frontend: TypeScript, React 19.3, Vite 8, Node.js 26 LTS
- Database: PostgreSQL 18
- Cache: Redis 8
- Local infrastructure: Docker Compose (PostgreSQL + Redis)
- Observability (after the walking skeleton): OpenTelemetry + Grafana
- Package manager for the SPA: npm

Patch drift on a machine (for example SDK 10.0.401 or Node 26.14) is acceptable. Major
versions above are the contract.

## Naming

- C#: types and methods PascalCase; private fields `_camelCase`; projects and folders follow
  the module names in `docs/architecture.md`.
- React: components PascalCase; hooks `use…`; file name matches the component.
- Tests: `Method_Scenario_Expected` (example: `Collect_WhenAlreadyCollected_Rejects`).
- Branches and commits: `docs/git.md`.
- Human-visible ids: Quote `TKF-YYYY-NNN`, Job `İŞ-NNN`. Internal primary keys: UUID.

## Error handling

- Expected business-rule failures use a typed domain/application result. Exceptions are not
  the control-flow path for those failures.
- HTTP errors use Problem Details (RFC 7807).
- Users never see stack traces, SQL, internal identifiers, or another tenant's existence.
- A missing or cross-tenant resource returns 404, not 403.
- Validation runs at the API boundary and in the CQRS pipeline. Domain still guards its own
  invariants.

## Data rules

- Money: C# `decimal`, PostgreSQL `numeric(18,2)`. `float` and `double` are forbidden.
- Amounts are VAT-exclusive. Storage keeps two decimal places. Input display uses a thousands
  separator and defaults to whole units (no kuruş) unless the user enters fractions.
- Timestamps are stored in UTC and shown in the organization's time zone.
- Periods are `YYYY-MM`.
- Every business row carries `tenant_id`.
- Overdue is computed, never stored.
- Scorecard totals are queries or views, not stored aggregate tables.

## Known traps

Empty at bootstrap. A line is added only when triage marks a finding real and a build-time
rule would have caught it.

## Enforced by tooling

`scripts/check` runs these activated steps:

- `[fast]` `backend-restore`, `frontend-ci`, `backend-build`, `frontend-typecheck`,
  `frontend-lint`, `frontend-unit`, `backend-unit` (`--filter Category=Unit`)
- full-only `integration` (`--filter Category!=Unit`, one worker) and `layout-375`
  (one browser worker)

Architecture tests enforce the forbidden dependencies in `docs/architecture.md`.
k6 stays commented until a later spec.
