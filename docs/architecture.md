# Architecture

Decided at bootstrap, 2026-12-23. Source: domain brief v2.0 and the interview.

## System overview

Company Scorecard is a multi-tenant SaaS management view for SMEs (5–100 people). It is a
**modular monolith**: one repository, one deployment, one PostgreSQL database. That choice
matches the v1 scale (≤10 users and ≤2,000 quotes per tenant per year) and keeps tenant
isolation in one place. The backend is Clean Architecture with CQRS; the frontend is a React
SPA that talks only to the HTTP API. Target actuals are never stored as a separate write
model: the scorecard is computed from the quote–job–collection chain.

## Modules / components and ownership

| Module | Single responsibility | Owns |
|---|---|---|
| Identity | Users, sign-in, roles, sessions | User accounts and credentials |
| Tenancy | Resolve and carry the current organization | Organization settings (currency, fiscal year, expense categories) |
| Customers | Lightweight customer card used as the quote/job anchor | Customer records and tags |
| Quotes | Quote lifecycle and append-only revision chain | Quotes and quote revisions |
| Jobs | Won or direct contracts, monthly allocation, collections | Jobs and revenue lines |
| Expenses | Expense entry and recurrence projection | Expenses and recurrence rules |
| Targets | Monthly targets and their change history | Targets and target versions |
| Scorecard | Read-only computed management view | Nothing persistent — queries only |
| PublicQuotes | Anonymous, token-bound quote view and approval | Public tokens and approval records |
| Import | Excel intake of customers, open quotes, and expenses | Import batches and validation results |
| EventLog | Append-only record of state changes and security events | Event entries |

Layers, dependencies pointing inward: **Domain** (chain rules) ← **Application** (CQRS) ←
**API**; **Infrastructure** (PostgreSQL, Redis, external services) implements ports.
Domain depends on no framework.

Tenancy: one database, row isolation. Every business table carries `tenant_id`. The ORM
global filter refuses a business query with no tenant context. Tenant resolution is by
JWT claim in spec 0002; subdomain routing stays out of that spec.


CQRS pipeline on every command and query: validation → RBAC → tenant context → telemetry
→ (queries) cache. Commands write; queries read. Scorecard aggregations may be cached in
Redis by tenant+period and must be invalidated by any command that writes a collection,
expense, or target for that period. The quote pipeline is not cached.

## Communication rules

- A module may call another module only through that module's public application contract.
- Scorecard and reports read; they never write another module's data.
- PublicQuotes is the only anonymous customer surface. Invite accept is a second token-bound
  Identity surface, reachable without sign-in. PublicQuotes does not share the internal
  API's authentication scheme. Internal modules do not call public token endpoints.
- Cross-module side effects that must be recorded (status change, revision, target edit,
  public view/approval) append to EventLog. EventLog is not a bus for business logic.
- The React app never opens a database, Redis, or domain-rule connection.

## Forbidden dependencies (make them testable)

- Domain never references Application, Infrastructure, API, UI, or any third-party framework package.
- A module never uses another module's internal types or storage — only its public interface.
- Scorecard never writes Quotes, Jobs, Expenses, or Targets.
- PublicQuotes never uses internal-API identity; internal modules never call public token routes.
- No business query runs without the tenant filter.
- The frontend never depends on Infrastructure or Domain assemblies.

## Deliberately out of scope

v1 is not a CRM (no contact history, activities, or marketing) and not accounting software
(no invoices, VAT ledger, or official books). Also out of v1: accounting-package integration,
multi-currency, quote PDF generation, public API, SSO, on-premises deployment, and month-end
locking. Brief §12 items deferred at bootstrap (accrual basis, partial collection, extra
target metrics, VAT display preference, pricing, public-approval legal weight, numeric rate
limits) stay out until a later spec.
