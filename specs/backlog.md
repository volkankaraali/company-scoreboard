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
