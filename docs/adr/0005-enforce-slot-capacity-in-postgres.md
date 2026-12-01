# 0005. Enforce slot capacity in Postgres

- Status: Accepted 2026-12-01
- Date: 2026-12-01
- Supersedes: none

## Context and problem
A slot must never take more orders than its capacity, including two customers
submitting at once (AC-004). Lowering capacity must not cancel orders (AC-022).

## Considered options
1. Counter row per slot with a conditional `UPDATE … WHERE booked < capacity` in the
   order transaction.
2. `SELECT … FOR UPDATE` on the slot, count orders, insert.
3. Serializable transactions with retry.

## Decision
Chosen: **conditional counter update**, because it is one statement, needs no retry
loop, and stays correct under any concurrency. Capacity comes from Scheduling at
order time, so lowering it only stops new orders (AC-022). Cancelling decrements the
counter in the same transaction (AC-009).

## Consequences
- Good: simple, fast, testable with parallel integration tests.
- Bad / accepted trade-off: the counter is derived data and must stay in step with
  order status changes; all changes go through Ordering.
- Revisit when: capacity becomes per product (out of scope in the spec).
