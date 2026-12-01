# 0004. Push counter updates over WebSockets

- Status: Accepted 2026-12-01
- Date: 2026-12-01
- Supersedes: none

## Context and problem
New orders must reach the counter tablet within 3 s (QS-002) and the tablet must show
offline within 5 s (QS-005). Tokens must stay out of the browser.

## Considered options
1. Server-Sent Events.
2. Polling every 2 s.
3. WebSockets.

## Decision
Chosen: **WebSockets**, chosen by the repo owner. Built on ASP.NET Core's WebSocket
middleware and the browser's native `WebSocket`, so no new dependency. The API listens
on Postgres `LISTEN orders_changed` and sends `orders_changed` messages plus a 2 s
heartbeat; the tablet refetches through the BFF. Caddy routes `/live` straight to the
API. Because the browser has no token, the BFF fetches a single-use ticket (random,
in API memory, 30 s) and the browser opens `/live?ticket=…`.

## Consequences
- Good: instant push, two-way channel available later, no extra packages.
- Bad / accepted trade-off: the ticket is our own short-lived handshake value; tickets
  live in one API process, so a second API instance would need a shared store.
  Alternative if the ticket is unwanted: proxy the WebSocket through the BFF.
- Revisit when: more than one API instance runs.
