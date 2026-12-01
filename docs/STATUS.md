# Status

<!-- Injected into every session (and after compaction) by the SessionStart hook.
     Keep it under ~40 lines. Claude updates it when phase, decisions or next step
     change. -->

- **Phase:** ui-design
- **State:** in progress
- **Feature:** Bakery pre-orders · spec `docs/spec.md` · design `docs/design.md` (not written)
- **Approvals:** Spec approved 2026-11-23 · UI approved 2026-12-01 · Design pending · Test report pending
- **Slice PRs:** none
- **Next step:** `/design` (app-side token files, visual tests, architecture).

## Open decisions
- None.

## Notes that must survive
- Repo config is bootstrapped without commands. Re-run `/repo-setup` once the first
  slice builds (adds allow rules, Stop hook, CI, branch protection).
- UI work is on branch `docs/preorders-ui` (off `main` at 1262dc8), uncommitted. Mockups: `docs/ui/screens/build.py` regenerates them.
