# Backlog — deferred findings

Findings triaged as **defer**: real, but fixed later by decision (`workflows/feature-development.md`,
step 7) — a human's, or `auto` by the Approvals rule (a Low/Info finding still reported after
fix-2 lands here with `Deferred by: auto`). Nothing lands here without that decision; noise is rejected in the triage record, not parked here.

- A criterion moved out at the ship gate (R-08, `→ moved to B-<n>`) lands here too, by the
  human's ship decision; the entry names the spec and criterion.
- One entry per finding, newest last. Delete the entry in the commit of the work that closes it.
- An entry that grows into new behavior becomes a spec (`specs/active/`), not a fix.

<!-- Format (labels stay English):
- **B-<n>** — <finding, one line> — Source: spec <NNNN>, review round <n> (<file:line>) — Severity: <…>
  — Recommendation: <the reviewer's action> — Deferred by: <name, or auto>, <YYYY-MM-DD>, <why>
  A decision deferred at bootstrap (its REPORT) uses Source: bootstrap <YYYY-MM-DD>.
-->

- **B-1** — Pricing model (per organization vs per user) is undecided — Source: bootstrap 2026-12-23 — Severity: Low
  — Recommendation: decide before a paid pilot; v1 can run without a billing rule — Deferred by: volkan karaali, 2026-12-23, brief §12 sales decision, not needed for the walking skeleton
- **B-2** — Legal weight of public quote approval is undecided (not an e-signature) — Source: bootstrap 2026-12-23 — Severity: Medium
  — Recommendation: treat v1 approval as order confirmation in terms of sale; get legal review before a paying customer relies on it — Deferred by: volkan karaali, 2026-12-23, brief §12, product can ship the token flow first
- **B-3** — Numeric rate-limit thresholds and public token lifetime need pilot calibration — Source: bootstrap 2026-12-23 — Severity: Medium
  — Recommendation: keep the bootstrap defaults (tight public IP+token limits, 21-day token) until the pilot measures false 429s — Deferred by: volkan karaali, 2026-12-23, brief §12
- **B-4** — Projection horizon for multi-year and open-ended monthly jobs is undecided — Source: bootstrap 2026-12-23 — Severity: Low
  — Recommendation: pick 12 months or contract end in the first Jobs spec that needs a forward view — Deferred by: volkan karaali, 2026-12-23, brief §12, scorecard v1 can show planned lines without a chosen horizon rule if the walking skeleton does not include projections
- **B-5** — layout-375 measures the error state because availability is not stubbed — Source: spec 0001, VERIFY round 1 (`scripts/layout-375.sh`) — Severity: Low
  — Recommendation: stub loading, empty, and error at 375 CSS pixels in a later spec — Deferred by: auto, 2026-12-23, criterion met on this skeleton; check step is narrower than AC-8
- **B-6** — EfIdentityStore.cs and Integration.Tests.csproj sit outside the approved plan file list — Source: spec 0002, review round 1 (`src/CompanyScorecard.Infrastructure/Persistence/EfIdentityStore.cs`) — Severity: Low
  — Recommendation: record Amendment A-3 adding those two paths; do not revert them — Deferred by: volkan karaali, 2026-12-23, Low plan-drift; Medium findings are fixed first
- **B-7** — HTTP errors use `{ error }` instead of Problem Details (RFC 7807) — Source: spec 0002, review round 1 (`src/CompanyScorecard.Api/Program.cs:145`) — Severity: Low
  — Recommendation: return Problem Details while keeping the same status codes and non-leaking UI copy — Deferred by: volkan karaali, 2026-12-23, convention gap; no 0002 criterion depends on the envelope
- **B-8** — Taken-email copy, keyboard reach, and person-name length lack dedicated tests — Source: spec 0002, review round 1 (`web/src/App.tsx:170`) — Severity: Low
  — Recommendation: add component tests for taken-email copy, labels, and keyboard reach; add a Domain test for person-name length — Deferred by: volkan karaali, 2026-12-23, coverage gap; mapped criteria already have named tests
- **B-9** — Dead moneyPattern ternary and unused DeleteRefreshTokensForUserAsync remain — Source: spec 0002, review round 1 (`web/src/App.tsx:181`) — Severity: Low
  — Recommendation: remove the dead ternary; drop or use DeleteRefreshTokensForUserAsync in a later session spec — Deferred by: volkan karaali, 2026-12-23, leftover with no criterion effect
- **B-10** — CORS allows credentials only from http://localhost:5173 in every environment — Source: spec 0002, review round 1 (`src/CompanyScorecard.Api/Program.cs:51`) — Severity: Info
  — Recommendation: keep for 0002; make the origin configurable before any non-local host — Deferred by: volkan karaali, 2026-12-23, matches this spec's local Vite origin
- **B-11** — AC-6 concurrent taken-email path is not independently shown to fail the unique-constraint catch — Source: spec 0002, VERIFY round 1 (`tests/CompanyScorecard.Integration.Tests/Organization_Create_RejectsInvalidAndTakenEmail.cs:42`) — Severity: Low
  — Recommendation: force the unique-constraint path in a later test; sequential Conflict and the unique index already cover this spec — Deferred by: volkan karaali, 2026-12-23, overlap weakly proved; mapped sequential evidence is enough for 0002
- **B-12** — PendingInvitationExistsAsync remains unused on the identity store — Source: spec 0003, review round 1 (`src/CompanyScorecard.Application/Identity/IIdentityStore.cs:26`) — Severity: Low
  — Recommendation: remove the unused member, or use it — Deferred by: volkan karaali, 2026-12-26, Low leftover; High and Medium findings are fixed first
- **B-13** — BusinessQuery_RequiresTenantContext asserts source text rather than a tenant-isolation query — Source: spec 0003, review round 1 (`tests/CompanyScorecard.Architecture.Tests/BusinessQuery_RequiresTenantContext.cs:10`) — Severity: Info
  — Recommendation: keep as a tripwire; isolation proof stays in the HTTP tests — Deferred by: volkan karaali, 2026-12-26, Info tripwire; no 0003 criterion depends on the scan
- **B-14** — AC-5 does not prove that after İptal the pending invite leaves the list or that a revoked invite has no copy action — Source: spec 0003, review round 2 (`tests/CompanyScorecard.Integration.Tests/Invitation_InvalidRevokedExpiredAndRateLimited.cs:31`) — Severity: Low
  — Recommendation: after revoke, assert the invite is absent from GET /members pending list; add a component test that İptal removes the row and its copy action — Deferred by: volkan karaali, 2026-12-26, Low proof gap; revoke already proves the link dies; expired and consumed leave-list are proven
