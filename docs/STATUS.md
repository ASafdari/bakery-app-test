# Status

<!-- Injected into every session (and after compaction) by the SessionStart hook.
     Keep it under ~40 lines. Claude updates it when phase, decisions or next step
     change. -->

- **Phase:** build
- **State:** in progress, review (slice 3: customer places an order; AC-001–AC-006, AC-028, QS-001, QS-007)
- **Feature:** Bakery pre-orders · spec `docs/spec.md` · design `docs/design.md`
- **Approvals:** Spec approved 2026-11-23 · UI approved 2026-12-01 · Design approved 2026-12-01 · Test report pending
- **Slice PRs:** slice 0 walking skeleton · https://github.com/ASafdari/bakery-app-test/pull/5 · merged
  · slice 1 owner manages bread · https://github.com/ASafdari/bakery-app-test/pull/7 · merged
  · slice 2 hours, slots, closed dates, details · https://github.com/ASafdari/bakery-app-test/pull/8 · merged
  · deploy fix: migrator image, GSS probe, Caddy /live matcher · https://github.com/ASafdari/bakery-app-test/pull/9 · merged
  · slice 3 customer places an order · https://github.com/ASafdari/bakery-app-test/pull/10 · in review
- **Next step:** Owner runs e2e and reviews PR #10 (CI `gates` must pass); then `/build` slice 4.
- **Accepted risks:** one host, no backups, no telemetry export, per-account lockout (design Q1, Q5, Q6, Q9).

## Open decisions
- None.

## Notes that must survive
- `/repo-setup` done (PR #6): CI `gates` job, Stop hook, sandbox exclusions for the
  integration tests and `tests/visual/run.sh`. Branch protection requires `gates` on `main`.
- Decided 2026-12-05: bread form gets an error summary (approved alert style; mockup admin-02
  predates it); malformed JSON bodies keep ASP.NET's 400 without `code` (design.md API contract);
  a counter session on `/admin` gets the owner sign-in (guard kept), e2e test changed to match.
- Slice 3 UI (2026-12-06): order judge approved; owner accepted the confirmation fix made after
  round 3 and dropping order-04 (loading slots; design.md Slice 3 Rules).
- Slice 3 rules decided 2026-12-06 (AC-028 seam `IFutureOrders`, BFF forwards client IP for
  the rate limit, phone format, `@axe-core/playwright` approved): design.md, Slice 3 "Rules".
- Slice 2 rules decided 2026-12-05 (format lists, seeded defaults, slot rules, IANA zones):
  recorded in design.md, Slice 2 "Rules".
- AC-020 "existing orders keep the name and price" and AC-022 "lowering capacity keeps
  existing orders" are untested until Ordering (slice 3): slice 3 must add both tests.
- Slice 2 UI differs from approved mockups (2026-12-06): closed dates use a native date input
  (admin-05 shows text in the owner's format); hours are HH:MM text inputs; the reopen dialog
  and affected-orders list wait for slice 8.
- Visual tests use a component harness (`web/visual/`): screen components with fixture
  data, no backend or login (decided 2026-12-04). Dependencies approved: dotnet-ef 10.0.15.
