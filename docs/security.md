# Security

Decided at bootstrap, 2026-12-23. Source: domain brief v2.0 §§7–9.

## Secrets

- Secrets never enter the repo, specs, prompts, or chat. `.env` is gitignored; provide `.env.example`.
- Agents never print secret values, even when debugging.

## Input & output

- Validate at the API boundary and again in the CQRS pipeline. Domain still enforces invariants.
- Use parameterized queries / the ORM. No string-built SQL.
- Excel import validates content and rejects formula injection (cells starting with `=`, `+`,
  `-`, `@` treated as text or refused, as the import spec decides).
- Production responses hide internal error detail. Security headers are on. Environment
  configuration is separate per environment.
- EventLog is append-only and records failed sign-in, authorization violations, and public-endpoint
  anomalies, plus domain state changes named in `docs/domain.md`.

## AuthN / AuthZ

Default deny. Every command and query runs the pipeline: validation → RBAC → tenant context →
telemetry → (queries) cache.

**Authentication (v1):** email + password, and Google/Microsoft sign-in. SSO is v2.
Passwords are stored only as a strong hash. Access JWTs are short-lived and refreshed.
Login has a brute-force threshold and account lockout. TLS everywhere.

**Authorization (v1 RBAC):**

| Role | Quotes | Jobs / revenue | Expenses | Targets | Scorecard | Members / invites |
|---|---|---|---|---|---|---|
| Owner | all | all | all | write | all | all |
| Sales | own quotes | read | — | — | read | none |
| Finance | read | record collections | all | — | read | none |
| Viewer | — | — | — | — | read | none |

A resource that belongs to another tenant, or that the caller may not see, returns **404**.

**Public quote link:** at least 128-bit random token, default lifetime 21 days, bound to one
quote. View and approval write IP and timestamp to EventLog. Approval redisplays the amount
and revision summary; the approval record is immutable. Numeric rate-limit thresholds and
final token lifetime are calibrated with the pilot; until then: tight IP+token limits on
public endpoints (429 on breach), a login brute-force threshold, and a per-user fair-use
limit on the internal API.

## Dependencies

A new third-party package needs a human approval. Before that, check license, maintenance
status, and known CVEs. Domain takes no NuGet or UI package. Prefer the stack already named
in `docs/conventions.md` over a new library for the same job.

## Review lens

Security is a mandatory dimension of every independent review (see `prompts/review.md`), not a
separate afterthought phase. Isolation tests ("another tenant's quote id returns 404 on every
endpoint") are part of the verification contract once the API exists.
