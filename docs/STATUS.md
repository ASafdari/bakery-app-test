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
- Bread edit form error summary: design.md Accessibility asks for a summary box linking to
  fields; approved mockup admin-02 has none, so slice 1 ships without it. Answer: repo owner.
- Shop account opening `/admin`: the BFF sends a counter session to the admin sign-in page
  (session per client), but `web/e2e/sign-in.test.ts` (from slice 0) expects 403. Change the
  test or the guard? Unverified until e2e runs. Answer: repo owner.
- A malformed JSON body (wrong types, empty) gets ASP.NET's 400 without the `code`
  extension. Map it to `catalog.validation`, or document the exception? Answer: repo owner.

## Notes that must survive
- `/repo-setup` done (PR #6): CI `gates` job, Stop hook, sandbox exclusions for the
  integration tests and `tests/visual/run.sh`. Branch protection requires `gates` on `main`.
- AC-020 "existing orders keep the name and price" is untested until Ordering (slice 3):
  slice 3 must add that test.
- Visual tests use a component harness (`web/visual/`): screen components with fixture
  data, no backend or login (decided 2026-12-04). Dependencies approved: dotnet-ef 10.0.15.
