# Spec 0002 — Identity and tenant

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0002-plan.md`
- Self-critique: done

## Intent

An Organization owner needs to open Company Scorecard inside their own Organization: create
the Organization, sign in with email and password, and see only that Organization's empty
scorecard. Success is: a person who is not signed in cannot see Organization data, and a
signed-in user of one Organization cannot read another Organization's record. This spec
does not deliver Google or Microsoft sign-in, user invitations, the Sales / Finance / Viewer
roles, subdomain routing, or Organization settings (currency, fiscal year, expense
categories).

Clarify decisions, 2026-12-23, volkan karaali accepted all Analyst recommendations:

- This spec is founding Owner, email and password, Organization, and isolation proof.
  Later specs, in order: invitations and the four roles; then Google and Microsoft sign-in.
- The first Organization is created self-serve: the person gives the Organization name,
  their name, email, and password, and becomes Owner.
- Sign-in in this spec is email and password only.
- An unsigned visitor sees sign-in and Organization creation. The empty scorecard appears
  only after sign-in. Screens in this spec stay readable at 375 CSS pixels.
- In v1 one email belongs to one Organization.
- Isolation proof here: unsigned access yields no Organization data; a user of Organization
  A cannot read Organization B's Organization record (404, no leak that the other
  Organization exists). Later endpoints keep the same 404 rule.
- This spec's only role is Owner.

Self-critique decisions, 2026-12-23, volkan karaali accepted all Analyst recommendations
G-1…G-11.

## Requirements

- R-1: A person can create an Organization by giving the Organization name, their name,
  email, and password, and is then signed in as that Organization's Owner.
- R-2: A person who already has an account can sign in with email and password.
- R-3: A signed-in person can sign out, and afterwards is treated as not signed in.
- R-4: A person who is not signed in cannot see Organization data or the empty scorecard.
- R-5: A signed-in Owner sees the empty scorecard of their own Organization, with no money
  amounts.
- R-6: A signed-in user of one Organization cannot read another Organization's record.
- R-7: Failed sign-in, invalid input, and a taken email are refused with a message that
  shows no internal detail and does not reveal another Organization's existence.
- R-8: Repeated failed sign-in is refused after a threshold, and a failed sign-in is
  recorded without the password.
- R-9: The product remains verifiable with the project's single verification command.
  Domain stays free of framework packages.
- R-10: A signed-in session survives a page reload until the person signs out. This spec
  sets no automatic session timeout.
- R-11: Email comparison ignores letter case. Leading and trailing spaces on names are
  trimmed; a name that is empty after trim is empty.

## User experience

- Flow: the user opens the web app → if the service cannot be reached, the error state is
  shown → if the service is available and the user is not signed in, the sign-in screen is
  shown → the user signs in, or opens Organization creation, creates the Organization, and
  is signed in → the empty scorecard of that Organization is shown → the user can sign out
  and returns to sign-in. A reload while signed in returns to the empty scorecard.
- States:
  - Loading: `Yükleniyor…` while availability or the signed-in session is unknown.
  - Sign-in: heading `Şirket Karnesi`; fields labelled `E-posta` and `Parola`; action
    `Giriş yap`; a path `Kurum oluştur` to Organization creation. The empty scorecard is
    not shown. There is one password field and no confirmation field.
  - Organization creation: fields labelled `Kurum adı`, `Ad`, `E-posta`, and `Parola`;
    action `Kurumu oluştur`; a path `Giriş yap` back to sign-in.
  - Success / empty scorecard: heading `Şirket Karnesi`, the Organization name, message
    `Karne için henüz veri yok.`, and action `Çıkış`. No amounts, targets, or collections.
  - Sign-in error: `Giriş bilgileri hatalı.` for an empty email or password, a wrong email
    or password, and a refused attempt after the failed-sign-in threshold. The message
    does not say which field failed.
  - Creation error: `Bu e-posta kullanılamıyor.` when the email already belongs to an
    account; `Bilgileri kontrol edin.` when a required field is empty, a name is outside
    1–80 characters after trim, the email is not an email, or the password is shorter than
    eight characters. No internal detail.
  - Service error: `Hizmete şu an ulaşılamıyor.` if the service cannot be reached; no
    stack trace, host name, or internal identifier.
  - No permission: a person who is not signed in does not see Organization data; a signed-in
    user asking for another Organization's record is refused without revealing that the
    other Organization exists.
- Design reference: none — the flow above is the design. Brief mockups are for later
  scorecard specs. The Turkish copy listed here is the approved copy for this spec.
- Accessibility: headings are headings; fields have labels matching the visible names;
  loading, error, and empty messages are text, not color alone; the keyboard can reach
  every field and action on sign-in, Organization creation, and the empty scorecard.

## Constraints & out of scope

- Out of scope: Google and Microsoft sign-in; SSO; invitations; Sales, Finance, and Viewer
  roles and the RBAC matrix beyond Owner; subdomain tenant routing; Organization settings
  (currency, fiscal year, expense categories, time zone); password reset; customers;
  quotes; jobs; collections; expenses; targets; real scorecard numbers; public quote links;
  Excel import; Redis-backed scorecard cache; k6; Grafana / OpenTelemetry dashboards;
  automatic session timeout; a password-confirmation field.
- Sensitive area: Identity and access; Tenant isolation; Personal data.
- One email belongs to one Organization. One User belongs to one Organization. Two
  Organizations may share the same name.
- Failed-sign-in threshold: five failed attempts for the same email, then further attempts
  for that email are refused for fifteen minutes. An unknown email uses the same counter
  and the same message. Source: `docs/security.md` requires a threshold and lockout;
  `specs/backlog.md` B-3 leaves the pilot calibration of numeric rate limits open, so this
  spec uses these defaults.
- Password: at least eight characters. The password is never shown back to the user.
- If two creations use the same email at the same time, only one account is created; the
  other attempt is refused as a taken email.
- Availability of the service itself stays reachable without sign-in, so the opening screen
  can still show loading and the service error. It carries no Organization data.
- Local verification on this Mac follows `docs/testing.md` (R-13): `/bin/dash ./scripts/check`.
- Split: proposed `0002` identity and tenant, then invitations and four roles, then Google
  and Microsoft sign-in; kept as this slice — volkan karaali, 2026-12-23, accepted the
  Analyst split. Self-critique raised the criterion count to twelve; the slice stays one
  user journey (create Organization, sign in, isolation).
- Phone-width: 375 CSS pixels, including sign-in, Organization creation, and the empty
  scorecard.
- Supersedes: 0001/AC-5, 0001/AC-6, 0001/AC-7, 0001/AC-8. `specs/done/0001-walking-skeleton.md`
  stays as shipped. This spec's AC-1, AC-8, and AC-9 are the opening-screen criteria after
  sign-in exists.

## Acceptance criteria

- [x] AC-1 — When the service is available and the user is not signed in, the opening screen shows sign-in (`Giriş yap`) and does not show `Karne için henüz veri yok.`
- [x] AC-2 — A person can create an Organization with a name of 1–80 characters, their name of 1–80 characters, a new email, and a password of at least eight characters, and then sees that Organization's empty scorecard: heading `Şirket Karnesi`, the Organization name, `Karne için henüz veri yok.`, and no money amounts.
- [x] AC-3 — A person with an existing account can sign in with the correct email and password and sees their Organization's empty scorecard. Letter case in the email does not matter. A reload while signed in still shows that empty scorecard.
- [x] AC-4 — After `Çıkış`, the person is not signed in and the opening screen shows sign-in, not the empty scorecard.
- [x] AC-5 — An empty email or password, or a wrong email or password, shows `Giriş bilgileri hatalı.` and does not say which field failed; after five failed attempts for that email, a further attempt within fifteen minutes is refused with the same message.
- [x] AC-6 — Organization creation with an empty required field, a name outside 1–80 characters after trim, an email that is not an email, or a password shorter than eight characters shows `Bilgileri kontrol edin.` and does not create an Organization; an email that already belongs to an account, including a concurrent second creation with the same email, shows `Bu e-posta kullanılamıyor.`
- [x] AC-7 — A person who is not signed in cannot read Organization data.
- [x] AC-8 — While availability or the signed-in session is unknown, the opening screen shows `Yükleniyor…`. When the service cannot be reached, it shows `Hizmete şu an ulaşılamıyor.` and no internal detail.
- [x] AC-9 — Sign-in, Organization creation, and the signed-in empty scorecard remain readable at 375 CSS pixels width, with no horizontal overflow.
- [x] AC-10 — The verification command still exits 0 on a machine that meets the documented prerequisites; the architecture check still fails if the domain layer depends on a framework package; after verification, no process or container started by that run is still alive.
- [x] AC-11 — A signed-in user of Organization A who asks for Organization B's record is refused, and the refusal does not reveal that Organization B exists.
- [x] AC-12 — A failed sign-in is written to the append-only event record, and that record does not contain the password.

## Definition of Done

- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)

| Metric | Value |
|---|---|
| Spec revisions | 1 |
| Fix rounds | 1 |
| Review findings: real / noise / deferred | 7 / 1 / 6 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |
