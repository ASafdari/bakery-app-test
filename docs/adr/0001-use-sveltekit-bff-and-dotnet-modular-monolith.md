# 0001. Use a SvelteKit BFF and a .NET modular monolith

- Status: Accepted 2026-12-01
- Date: 2026-12-01
- Supersedes: none

## Context and problem
One bakery, about 100 orders a day (spec Constraints), three UIs (customer, counter,
owner), background work (email retry AC-008, retention AC-031) and live counter
updates (QS-002). Self-hosted with Docker Compose. The team's stack is .NET, SvelteKit
and Postgres.

## Considered options
1. SvelteKit BFF for all UI and sessions + ASP.NET Core modular monolith for data,
   rules and background jobs.
2. SvelteKit full-stack only, with a separate Node worker for jobs.
3. .NET only, UI in Razor Pages or Blazor.

## Decision
Chosen: **option 1**, because it matches the team's rules for both runtimes, keeps
tokens on the server (BFF), and puts jobs and transactions in .NET where the outbox and
`BackgroundService` patterns are routine. Modules: Catalog, Scheduling, Settings,
Ordering, Notifications, Staff, each owning its own Postgres schema.

## Consequences
- Good: clear split; modules can be extracted later without changing the UI.
- Bad / accepted trade-off: two runtimes to build, deploy and monitor; an extra
  network hop on every page load.
- Revisit when: a second bakery or a native app needs the API directly, or the hop
  shows up against QS-001.
