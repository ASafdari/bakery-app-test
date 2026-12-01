# Status

<!-- Injected into every session (and after compaction) by the SessionStart hook.
     Keep it under ~40 lines. Claude updates it when phase, decisions or next step
     change. -->

- **Phase:** design
- **State:** in progress
- **Feature:** Bakery pre-orders · spec `docs/spec.md` · design `docs/design.md`
- **Approvals:** Spec approved 2026-11-23 · UI approved 2026-12-01 · Design approved 2026-12-01 · Test report pending
- **Slice PRs:** none
- **Next step:** `/build` slice 0 (walking skeleton), then re-run `/repo-setup`.
- **Accepted risks:** one host, no backups, no telemetry export (design Q1, Q5, Q6).

## Open decisions
- None. Design review answers are in `docs/design.md` (Decisions from review).

## Notes that must survive
- Repo config is bootstrapped without commands. Re-run `/repo-setup` once the first
  slice builds (adds allow rules, Stop hook, CI, branch protection).
- Design work is on branch `docs/preorders-design` (off `main` at f04d1e8), uncommitted. Mockups: `docs/ui/screens/build.py` regenerates them.
