# Spec 0003 — Invitations and four roles

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0003-plan.md`
- Self-critique: done

## Intent

An Organization Owner needs to bring colleagues into Company Scorecard with one of the four
roles — Owner, Sales, Finance, or Viewer — so the right person can work in that Organization
and a Viewer can only look. Success is: an invited person opens a time-limited invite link,
joins that Organization with the assigned role, and signs in; a person who was not invited
cannot join; a member of another Organization cannot be pulled in by an invite; on the
screens that exist today, each role sees only what that role may see. This spec does not
send invitation email, deliver Google or Microsoft sign-in, or add quotes, jobs, expenses,
targets, real scorecard amounts, member removal, or Organization settings.

Clarify decisions, 2026-12-26, volkan karaali accepted all Analyst recommendations:

- The Owner enters an email and a role. The product creates a time-limited, single-use
  invite link bound to that email, that role, and that Organization. The Owner copies the
  link and delivers it outside the product. This spec does not send email.
- Only an Owner invites, sees the member list, revokes a pending invite, and changes a
  member's role. Sales, Finance, and Viewer cannot.
- The invitee opens the link, sees the Organization name and the assigned role, enters
  their name and password under the same rules as spec 0002, and is signed in. An expired,
  used, revoked, or unknown link shows one generic refusal and does not say which case
  applied.
- All four roles can sign in and see their Organization's empty scorecard
  (`Karne için henüz veri yok.`). Only an Owner sees member and invite management. The
  quote, job, expense, and target columns of the RBAC matrix in `docs/security.md` stay
  for the later specs that add those surfaces; each such spec enforces its own column.
- An email that already belongs to an account in any Organization cannot be invited. The
  Owner sees `Bu e-posta kullanılamıyor.` The message does not say whether the address
  belongs to this Organization or another.
- An invite lasts 7 days. An Owner can revoke a pending invite and change a member's role
  among the four roles. The last remaining Owner cannot be demoted. An Owner may invite
  another Owner. This spec does not remove a member. A role change takes effect on the
  next session refresh or the next sign-in.
- A signed-in Owner reaches `Üyeler` from the empty scorecard. The members screen lists
  members and pending invites. The invite form uses `E-posta`, `Rol`, and `Davet oluştur`;
  after create, the copyable link is shown. Other roles do not see `Üyeler`. Screens stay
  readable at 375 CSS pixels. There is no design file; the flow is the design.
- Invitations and the four roles stay one spec: without invitations the other roles have
  no users; without roles an invitation has no meaning. Source of the sequence: spec 0002.

Self-critique decisions, 2026-12-26, volkan karaali accepted all Analyst recommendations
G-1…G-8 and the R-10 recommendation:

- A pending invite's link can be copied again from its row. A used, revoked, or expired
  invite has no copy action.
- Holding a valid invite link is enough to open accept. The invited email is shown
  read-only. This spec does not prove mailbox ownership.
- If clipboard copy fails, the link stays selectable and the screen shows
  `Bağlantıyı seçip kopyalayın.`
- An Owner may change their own role when another Owner remains. The last Owner cannot
  demote themselves.
- A pending invite's role is not edited. The Owner revokes it and creates a new invite.
- A refused invite-accept burst creates no account and shows `Daha sonra yeniden deneyin.`
  with no internal detail.
- Members are listed with Owners first, then by name. Pending invites are listed by
  creation time.
- When this spec ships, `docs/security.md` gains a Members / invites column: Owner all;
  Sales, Finance, and Viewer none.
- Invite accept is a second token-bound Identity surface, reachable without sign-in. The
  public quote link remains the only anonymous customer surface. When this spec ships,
  `docs/domain.md` and `docs/architecture.md` record that split.

## Requirements

- R-1: A signed-in Owner can invite a person by giving an email and one of the four roles,
  and then receives a copyable invite link for that invitation.
- R-2: A person who opens a valid invite link can join that Organization by giving their
  name and a password, and is then signed in with the invited role. Holding the valid
  link is enough; mailbox ownership is not proven in this spec.
- R-3: A signed-in user of any of the four roles sees their own Organization's empty
  scorecard, with no money amounts.
- R-4: Only a signed-in Owner can list members, list pending invites, create an invite,
  copy a pending invite's link, revoke a pending invite, or change a member's role.
- R-5: A person who is not an Owner, and a person who is not signed in, cannot read or
  change that Organization's members or invites. The refusal does not reveal another
  Organization's existence.
- R-6: An invite link is bound to one Organization, one email, and one role. It works once.
  After 7 days, after use, or after revoke, it no longer creates an account. A pending
  invite's role is not changed in place.
- R-7: An email that already belongs to an account, including the Owner's own email and a
  current member's email, is refused for a new invite. Letter case in the email does not
  matter.
- R-8: Invalid invite input and a failed invite accept are refused with a message that
  shows no internal detail and does not reveal another Organization's existence.
- R-9: An Organization always keeps at least one Owner. The last Owner cannot be demoted
  to another role, including by changing their own role.
- R-10: After an Owner changes a member's role, that member keeps the previous role until
  the next session refresh or the next sign-in, and then has the new role. An Owner may
  change their own role when another Owner remains.
- R-11: Invite create, invite accept, invite revoke, role change, and a refused member or
  invite action are written to the append-only event record, without the password and
  without the invite secret.
- R-12: Spec 0002 behavior stays: Organization creation, email-and-password sign-in,
  sign-out, session reload, failed-sign-in lockout, and tenant isolation of the
  Organization record.
- R-13: The product remains verifiable with the project's single verification command.
  Domain stays free of framework packages.
- R-14: Leading and trailing spaces on names are trimmed; a name that is empty after trim
  is empty. Email comparison ignores letter case.
- R-15: A burst of invite-accept attempts that would guess links is refused; no account
  is created from that burst.

## User experience

- Flow: the Owner signs in → sees the empty scorecard and `Üyeler` → opens `Üyeler` →
  sees members and pending invites → creates an invite with email and role → copies the
  invite link and delivers it outside the product → the invitee opens the link while not
  signed in → sees the Organization name, the invited email, and the assigned role →
  enters name and password → is signed in and sees that Organization's empty scorecard.
  A Sales, Finance, or Viewer user signs in and sees the empty scorecard without `Üyeler`.
  The Owner can copy a pending invite's link again, revoke a pending invite, and change a
  member's role from `Üyeler`.
- States:
  - Loading: `Yükleniyor…` while availability, the signed-in session, or the invite link
    is unknown.
  - Sign-in and Organization creation: unchanged from spec 0002.
  - Empty scorecard, Owner: heading `Şirket Karnesi`, the Organization name,
    `Karne için henüz veri yok.`, action `Üyeler`, and action `Çıkış`. No amounts,
    targets, or collections.
  - Empty scorecard, Sales / Finance / Viewer: the same heading, Organization name, empty
    message, and `Çıkış`. `Üyeler` is not shown.
  - Members: heading `Üyeler`; a list of members with name, email, and role in Turkish
    (`Sahip`, `Satış`, `Finans`, `İzleyici`), Owners first, then by name; heading
    `Bekleyen davetler`; each pending invite shows email, role, action
    `Bağlantıyı kopyala`, and action `İptal`, listed by creation time; when none are
    pending, `Bekleyen davet yok.`; invite fields labelled `E-posta` and `Rol`; action
    `Davet oluştur`; a path back to the empty scorecard. A pending invite's role is not
    edited on this screen.
  - Invite created: the invite link is shown as selectable text; action
    `Bağlantıyı kopyala`; after a successful copy, `Bağlantı kopyalandı.` If copy fails,
    `Bağlantıyı seçip kopyalayın.`
  - Invite accept: heading `Daveti kabul et`; the Organization name; the invited email as
    read-only text; the assigned role in Turkish; fields labelled `Ad` and `Parola`;
    action `Katıl`. The email is not typed again. There is one password field and no
    confirmation field.
  - Invite invalid: `Bu davet kullanılamıyor.` for an unknown, expired, used, or revoked
    link, and for a concurrent second accept of the same invite. The message does not say
    which case applied.
  - Invite accept rate-limited: `Daha sonra yeniden deneyin.` No account is created. No
    internal detail.
  - Invite form error: `Bilgileri kontrol edin.` when the email is empty or not an email,
    or the role is missing or not one of the four roles. `Bu e-posta kullanılamıyor.` when
    the email already belongs to an account or already has a pending invite in this
    Organization.
  - Invite accept error: `Bilgileri kontrol edin.` when the name is empty, the name is
    outside 1–80 characters after trim, or the password is shorter than eight characters.
  - Last Owner: an attempt to change the last Owner to another role, including the last
    Owner changing their own role, shows `Kurumda en az bir Sahip kalmalı.` and does not
    change the role.
  - Signed-in visitor on an invite link: `Daveti kabul etmek için önce çıkış yapın.` The
    current session is unchanged and the invite is not consumed.
  - No permission: a signed-in Sales, Finance, or Viewer user who asks for members or
    invites is refused and does not see member data; the empty scorecard remains the
    signed-in view. A person who is not signed in cannot read members or invites. A user
    of Organization A cannot read Organization B's members or invites, and the refusal
    does not reveal that Organization B exists.
  - Service error: `Hizmete şu an ulaşılamıyor.` if the service cannot be reached; no
    stack trace, host name, or internal identifier.
- Design reference: none — the flow above is the design. The Turkish copy listed here is
  the approved copy for this spec.
- Accessibility: headings are headings; fields have labels matching the visible names;
  role choices use the Turkish names above; loading, error, empty, and success messages
  are text, not color alone; the keyboard can reach every field and action on the empty
  scorecard, members, invite create, invite copy, invite accept, `İptal`, and a pending
  invite's `Bağlantıyı kopyala`.

## Constraints & out of scope

- Out of scope: sending invitation email; proving mailbox ownership; editing a pending
  invite's role; Google and Microsoft sign-in; SSO; subdomain tenant routing; Organization
  settings; password reset; member removal; changing the founding Owner's email; quotes;
  jobs; collections; expenses; targets; real scorecard numbers; public quote links; Excel
  import; Redis-backed scorecard cache; k6; Grafana / OpenTelemetry dashboards; automatic
  session timeout; a password-confirmation field; enforcing the quote / job / expense /
  target columns of the RBAC matrix.
- Sensitive area: Identity and access; Tenant isolation; Personal data.
- Invite accept is a token-bound Identity surface reachable without sign-in. The public
  quote link remains the only anonymous customer surface. `docs/domain.md` and
  `docs/architecture.md` are updated to that split when this spec ships. Decision:
  volkan karaali, 2026-12-26, accepted the Analyst R-10 recommendation.
- When this spec ships, `docs/security.md` adds a Members / invites column: Owner all;
  Sales, Finance, and Viewer none.
- One email belongs to one Organization. One User belongs to one Organization.
- Invite lifetime: 7 days from creation. An expired invite leaves the pending list.
- Invite secret: the link is unguessable and bound to one Organization, one email, and
  one role. The secret is never written to the event record.
- Password: at least eight characters. The password is never shown back to the user.
- Name length: 1–80 characters after trim, same as spec 0002.
- If two accepts use the same invite at the same time, only one account is created; the
  other attempt sees `Bu davet kullanılamıyor.`
- A pending invite for an email blocks a second pending invite for that email in the same
  Organization.
- Failed-sign-in lockout stays as spec 0002. Numeric invite-accept rate limits stay with
  `specs/backlog.md` B-3 until the pilot. Until then, invite accept uses the same default
  as sign-in lockout: five refused or failed accepts for the same invite link or the same
  caller, then further attempts for fifteen minutes show `Daha sonra yeniden deneyin.`
  Source: `docs/security.md` requires tight limits on token surfaces; B-3 leaves the
  pilot calibration of numeric rate limits open, so this spec uses these defaults.
- Local verification on this Mac follows `docs/testing.md` (R-13): `/bin/dash ./scripts/check`.
- Split: proposed `0003` invitations, then a separate four-roles spec; kept as one —
  volkan karaali, 2026-12-26, accepted the Analyst recommendation at clarify. The two
  capabilities are one user journey: an Owner brings a person in with a role.
  Self-critique raised the criterion count; the slice stays one journey.
- Phone-width: 375 CSS pixels, including empty scorecard, members, invite accept, invite
  invalid, and invite accept rate-limited.
- Preserves: spec 0002 criteria except where this spec adds `Üyeler` to the Owner empty
  scorecard and lets Sales, Finance, and Viewer sign in to that empty scorecard.
  `specs/done/0002-identity-and-tenant.md` stays as shipped.

## Acceptance criteria

- [ ] AC-1 — A signed-in Owner can open `Üyeler`, invite a new email as `Satış`, `Finans`, `İzleyici`, or `Sahip`, and then sees a copyable invite link and that invite in `Bekleyen davetler`. The same pending link can be copied again from its row. Members are listed with Owners first, then by name. Pending invites are listed by creation time.
- [ ] AC-2 — A person who is not signed in can open a valid invite link, see the Organization name, the invited email as read-only text, and the assigned role, join with a name of 1–80 characters and a password of at least eight characters, and then sees that Organization's empty scorecard with no money amounts. Holding the valid link is enough; the email is not typed again. A Sales, Finance, or Viewer user does not see `Üyeler`. An Owner does.
- [ ] AC-3 — Each of the four roles can sign in with email and password and sees their Organization's empty scorecard. A reload while signed in still shows that empty scorecard. After `Çıkış`, the person is not signed in.
- [ ] AC-4 — A signed-in Sales, Finance, or Viewer user cannot list members, create an invite, copy an invite link, revoke an invite, or change a role. A person who is not signed in cannot do those actions either. The refusal does not reveal member data.
- [ ] AC-5 — An unknown, expired, used, or revoked invite link shows `Bu davet kullanılamıyor.` and does not create an account. After the Owner uses `İptal`, that pending invite leaves the list and its link is refused the same way. An expired invite leaves the pending list. A used, revoked, or expired invite has no copy action.
- [ ] AC-6 — Invite create with an empty or non-email address, or with a missing or unknown role, shows `Bilgileri kontrol edin.` and creates no invite. Invite accept with an empty name, a name outside 1–80 characters after trim, or a password shorter than eight characters shows `Bilgileri kontrol edin.` and creates no account.
- [ ] AC-7 — Inviting an email that already belongs to an account in this or another Organization, the Owner's own email, or an email that already has a pending invite in this Organization shows `Bu e-posta kullanılamıyor.` and creates no invite. The message does not say which Organization holds the address.
- [ ] AC-8 — An Owner can change a member's role among the four roles, including their own role when another Owner remains. The last remaining Owner cannot be changed to another role, including by changing their own role, and the screen shows `Kurumda en az bir Sahip kalmalı.` After a successful role change, the member still has the previous role until the next session refresh or sign-in, and then has the new role. A pending invite's role cannot be edited in place.
- [ ] AC-9 — A signed-in user of Organization A who asks for Organization B's members or invites is refused, and the refusal does not reveal that Organization B exists. An invite for Organization A cannot create a user in Organization B.
- [ ] AC-10 — While availability, the signed-in session, or the invite link is unknown, the screen shows `Yükleniyor…`. When the service cannot be reached, it shows `Hizmete şu an ulaşılamıyor.` and no internal detail.
- [ ] AC-11 — The Owner empty scorecard, members, invite accept, invite invalid, and invite accept rate-limited screens remain readable at 375 CSS pixels width, with no horizontal overflow.
- [ ] AC-12 — Invite create, invite accept, invite revoke, role change, and a refused member or invite action are written to the append-only event record, and that record contains neither the password nor the invite secret.
- [ ] AC-13 — A signed-in person who opens an invite link sees `Daveti kabul etmek için önce çıkış yapın.`, stays signed in, and does not consume the invite. Two concurrent accepts of the same valid invite create only one account; the other attempt shows `Bu davet kullanılamıyor.`
- [ ] AC-14 — After five refused or failed invite-accept attempts for the same invite link or the same caller, a further attempt within fifteen minutes shows `Daha sonra yeniden deneyin.` and creates no account.
- [ ] AC-15 — If copying the invite link fails, the link stays selectable and the screen shows `Bağlantıyı seçip kopyalayın.` A successful copy shows `Bağlantı kopyalandı.`
- [ ] AC-16 — The verification command still exits 0 on a machine that meets the documented prerequisites; the architecture check still fails if the domain layer depends on a framework package; after verification, no process or container started by that run is still alive. Spec 0002 Organization creation, sign-in, lockout, and Organization-record isolation still hold.

## Definition of Done

- [ ] Every acceptance criterion mapped to proof (test or reproducible observation)
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Docs / ADRs updated if behavior or architecture changed
- [ ] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)

| Metric | Value |
|---|---|
| Spec revisions | |
| Fix rounds | |
| Review findings: real / noise / deferred | |
| Regressions introduced | |
| Bugs escaped to production | |
