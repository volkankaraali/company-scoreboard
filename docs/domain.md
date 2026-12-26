# Domain

Decided at bootstrap, 2026-12-23. Source: domain brief v2.0. Document language is English;
the product UI is Turkish. Brief glossary maps TR terms to the names below.

## Ubiquitous language

| Term | Meaning | Notes / not to be confused with |
|---|---|---|
| Organization | One tenant company using the product | Not a Customer |
| Tenant | Isolation boundary of one Organization | Every business row belongs to one tenant |
| User | A person who signs in to one Organization | Roles: Owner, Sales, Finance, Viewer |
| Owner | Organization owner / GM; sets targets; full write | Brief: Sahip |
| Sales | Owns the quote pipeline | Sees own quotes; no expense or target write |
| Finance | Collections, revenue plan, expenses | Brief: Finans / Operasyon |
| Viewer | Read-only scorecard (partner, investor, advisor) | Sees amounts; changes nothing |
| Customer | Lightweight card: name, contact, tags | Not a CRM account history |
| Quote | Versioned commercial offer, id `TKF-YYYY-NNN` | Not a Job |
| QuoteRevision | Append-only version of a Quote (`R0`, `R1`, …) | Not a separate Quote |
| Pipeline | Open quotes, their status and age | Brief: Teklif Hattı |
| Win rate | Share of closed quotes that were Won | Fed by Lost reason codes |
| Job | Contract created from a Won quote or opened directly, id `İŞ-NNN` | Brief: İş (sözleşme) |
| Allocation template | How a Job amount is spread across months | One-shot / N equal / monthly recurring / manual |
| RevenueLine | One month of a Job's planned revenue | Status: Waiting or Collected |
| Collection | Marking a RevenueLine Collected, with date and optional note | Brief: Tahsilat. Cash basis actual |
| Overdue collection | A Waiting RevenueLine whose period has passed | Computed; not a stored status |
| Expense | Dated cost with an organization-defined category | Recurring expenses project forward |
| Target | Amount for one month and one metric | v1 metric: collected revenue |
| Actual | Target achievement, flowed from collections | Never entered by hand |
| Scorecard | Computed opening view: target vs actual, pipeline, income−expense, overdue, projection | A view, not an entity |
| Public quote link | Time-limited, single-quote token URL for the customer to view and approve | Only anonymous customer surface |
| Invite link | Time-limited, single-use Identity URL that lets an invited person join one Organization | Token-bound Identity surface; not a customer surface |
| EventLog | Append-only record of domain and security events | Not editable history |
| Period | Calendar month `YYYY-MM` | Quarter and year roll up from months |

## Business rules

- BR-1: Target actuals are never entered by hand; they flow from collections on the chain.
- BR-2: Any design that asks the user to type the same figure twice is rejected.
- BR-3: Quote status moves Draft → Sent → (InRevision → Sent) → Won | Lost | Withdrawn.
- BR-4: A revision is a new QuoteRevision on the same Quote; older revisions are never deleted. The latest revision is current.
- BR-5: A Lost quote closes with a reason code: Price, Competitor, Timing, or Other.
- BR-6: Winning a quote opens a Job whose contract amount is the latest revision amount, then asks for an allocation template and creates RevenueLines.
- BR-7: A Job may be opened without a Quote (direct contract). The chain is the default, not a hard requirement.
- BR-8: Job status moves Active → Completed | Cancelled.
- BR-9: RevenueLine status moves Waiting → Collected. Overdue is Waiting plus a past period; it is not stored.
- BR-10: Amounts are VAT-exclusive management figures. v1 actuals use cash basis: actual = collection.
- BR-11: v1 has one currency per Organization.
- BR-12: A Target is month × metric. v1 metric is collected revenue. Quarter and year targets are the sum of month targets. A separately entered quarter target may exist; a mismatch is shown as a warning.
- BR-13: Target changes are historied (who, when, previous value).
- BR-14: v1 month close is a view, not a lock. Past months stay editable; EventLog records the change.
- BR-15: Scorecard totals are queries or views. Monthly aggregate tables are not stored.
- BR-16: Organizations are fully isolated from each other.
- BR-17: Recurring expenses propose future months; Finance confirms with one action.

## Key domain invariants

- Actuals always come from the chain (BR-1, BR-2).
- Quote revisions and EventLog are append-only.
- A business row without `tenant_id`, or a query that can return another tenant's row, is a defect.
- Cross-tenant or unauthorized access returns 404, never a payload that proves the row exists.
- Money uses decimal types (see `docs/conventions.md`).
- Public quote approval is bound to one quote and one token; the approval record is immutable.

## Sensitive areas

A spec that touches one of these names it in Constraints (`Sensitive area: <name>`). In these
areas every gate stays the human's.

- **Tenant isolation** — another organization's quotes, jobs, or amounts must never leak.
- **Identity and access** — sign-in, tokens, the four roles, and RBAC.
- **Public quote link** — the only anonymous customer surface: token, approval, rate limit.
- **Invite accept** — a second token-bound Identity surface, reachable without sign-in; it is not a customer surface.
- **Money figures** — contract amounts, collections, targets, and scorecard numbers.
- **Personal data** — user email and customer contact details.
- **Excel import** — bulk intake, including formula-injection risk.
