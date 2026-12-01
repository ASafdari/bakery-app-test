# 0006. Send email through an outbox over SMTP

- Status: Accepted 2026-12-01
- Date: 2026-12-01
- Supersedes: none

## Context and problem
An order must be saved even when email fails, with retries for 24 h and an "email not
sent" flag after that (AC-007, AC-008). Modules must not share tables.

## Considered options
1. Ordering outbox in the order transaction → dispatcher → Notifications module →
   SMTP (MailKit) to a relay the owner configures.
2. Same, with a transactional email HTTP API.
3. A message broker (Rebus/Wolverine) with its outbox.

## Decision
Chosen: **option 1**, chosen by the repo owner: no vendor SDK, works with any relay,
and an in-process outbox (about 100 lines) avoids a broker for one event type.
Backoff 1 m, 5 m, 15 m, 1 h, then hourly until 24 h; then Notifications calls
Ordering's public API to set `email_status = failed`.

## Consequences
- Good: order and email intent commit together; failures are visible to the owner.
- Bad / accepted trade-off: we own the dispatcher and retry code; SMTP gives little
  delivery feedback.
- Revisit when: more event types or consumers appear (then use a library outbox).
