# Spec 0001 — Walking skeleton

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0001-plan.md`
- Self-critique: done

## Intent

The team needs a first runnable slice of Company Scorecard so later features have a real
toolchain, a verification contract, and a visible product shell. Success is: one verification
command builds and tests the backend and the web app, the service can report that it is up,
and a person can open the app and see a Turkish empty scorecard shell. This spec does not
deliver sign-in, tenant data, quotes, jobs, collections, targets, or real scorecard figures.

## Requirements

- R-1: The product can be built and verified with the project's single verification command.
- R-2: The backend and the web app both participate in that verification.
- R-3: A running service can report that it is available.
- R-4: Full verification uses real local data stores for that availability proof and leaves
  those stores stopped when verification ends.
- R-5: A person opening the web app sees the product name and an empty scorecard state with
  no money amounts.
- R-6: The opening screen has loading and error states; the error state shows no internal detail.
- R-7: The domain layer stays free of framework packages, proven by an automated architecture check.
- R-8: Verification leaves no leftover processes or containers from the run.

## User experience

- Flow: the user opens the web app → the app asks whether the service is available → the user
  sees the product shell and the empty scorecard state.
- States:
  - Loading: `Yükleniyor…` while availability is unknown.
  - Success / empty: title `Şirket Karnesi` and empty-state message `Karne için henüz veri yok.`
    No amounts, targets, or collections are shown.
  - Error: `Hizmete şu an ulaşılamıyor.` if the service cannot be reached; no stack trace, host
    name, or internal identifier.
  - No permission: none — this spec has no sign-in and no roles.
- Design reference: none — the flow above is the design. Brief mockups are for later scorecard
  specs, not this shell.
- Accessibility: the title is a heading; loading, empty, and error messages are text, not
  color alone; the page is usable with keyboard focus on the document.

## Constraints & out of scope

- Out of scope: sign-in and roles; organizations and tenant data; customers; quotes; jobs;
  collections; expenses; targets; real scorecard numbers; public quote links; Excel import;
  Redis-backed scorecard cache; k6; Grafana / OpenTelemetry dashboards; month close; mobile
  layouts beyond a readable opening screen.
- Sensitive area: none — this spec shows no money figures, identity, personal data, tenant
  rows, public tokens, or Excel files.
- Local verification on this Mac follows `docs/testing.md` (R-13): `/bin/dash ./scripts/check`.
- k6 stays full-only work for a later spec (`docs/testing.md`).
- Split: proposed none; kept as one — human, 2026-12-23, one capability (the product can be
  built, verified, and opened). Ten acceptance criteria stay inside this spec.
- Phone-width for AC-8: 375 CSS pixels.

## Acceptance criteria

- [ ] AC-1 — After the skeleton exists, the verification command exits 0 on a machine that meets the documented prerequisites.
- [ ] AC-2 — Verification builds the backend and runs its automated tests, including the architecture check.
- [ ] AC-3 — Verification type-checks, lints, and runs the web app's component tests.
- [ ] AC-4 — Full verification starts the data stores it needs, proves the running service reports that it is available, and stops those stores before the command ends.
- [ ] AC-5 — When the service is available, the opening screen shows the heading `Şirket Karnesi` and the message `Karne için henüz veri yok.`, and shows no money amounts.
- [ ] AC-6 — While availability is unknown, the opening screen shows `Yükleniyor…`.
- [ ] AC-7 — When the service cannot be reached, the opening screen shows `Hizmete şu an ulaşılamıyor.` and no internal detail.
- [ ] AC-8 — The opening screen remains readable at 375 CSS pixels width, with no horizontal overflow.
- [ ] AC-9 — The architecture check fails if the domain layer depends on a framework package.
- [ ] AC-10 — After verification finishes, no process or container started by that run is still alive.

## Definition of Done

- [ ] Every acceptance criterion mapped to proof (test or reproducible observation)
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Docs / ADRs updated if behavior or architecture changed
- [ ] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)

| Metric | Value |
|---|---|
| Spec revisions | 1 |
| Fix rounds | 1 |
| Review findings: real / noise / deferred | 2 / 3 / 1 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |
