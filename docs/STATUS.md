# Status

<!-- Injected into every session (and after compaction) by the SessionStart hook.
     Keep it under ~40 lines. Claude updates it when phase, decisions or next step
     change. -->

- **Phase:** build
- **State:** in progress (slice 1: owner manages bread, AC-020, AC-023, AC-027)
- **Feature:** Bakery pre-orders · spec `docs/spec.md` · design `docs/design.md`
- **Approvals:** Spec approved 2026-11-23 · UI approved 2026-12-01 · Design approved 2026-12-01 · Test report pending
- **Slice PRs:** slice 0 walking skeleton · https://github.com/ASafdari/bakery-app-test/pull/5 · merged
- **Next step:** Repo owner pushes `feat/owner-manages-bread` and opens the slice 1 PR; then slice 2.
- **Accepted risks:** one host, no backups, no telemetry export, per-account lockout (design Q1, Q5, Q6, Q9).

## Open decisions
- None.

## Notes that must survive
- `/repo-setup` done (PR #6): CI `gates` job, Stop hook, sandbox exclusions for the
  integration tests and `tests/visual/run.sh`. Branch protection requires `gates` on `main`.
- Decided 2026-12-05: bread form gets an error summary (approved alert style; mockup admin-02
  predates it); malformed JSON bodies keep ASP.NET's 400 without `code` (design.md API contract);
  a counter session on `/admin` gets the owner sign-in (guard kept), e2e test changed to match.
- AC-020 "existing orders keep the name and price" is untested until Ordering (slice 3):
  slice 3 must add that test.
- Visual tests use a component harness (`web/visual/`): screen components with fixture
  data, no backend or login (decided 2026-12-04). Dependencies approved: dotnet-ef 10.0.15.
