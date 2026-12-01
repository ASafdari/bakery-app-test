# Status

<!-- Injected into every session (and after compaction) by the SessionStart hook.
     Keep it under ~40 lines. Claude updates it when phase, decisions or next step
     change. -->

- **Phase:** build
- **State:** in progress (slice 0 merged)
- **Feature:** Bakery pre-orders · spec `docs/spec.md` · design `docs/design.md`
- **Approvals:** Spec approved 2026-11-23 · UI approved 2026-12-01 · Design approved 2026-12-01 · Test report pending
- **Slice PRs:** slice 0 walking skeleton · https://github.com/ASafdari/bakery-app-test/pull/5 · merged
- **Next step:** Re-run `/repo-setup` (CI, Stop hook, sandbox exclusion for Docker tests, branch protection), then `/build` slice 1.
- **Accepted risks:** one host, no backups, no telemetry export (design Q1, Q5, Q6).

## Open decisions
- QS-006 says lockout is "per account and IP"; Keycloak locks the account for every IP, so anyone can keep the shared shop account locked. Accept per-account lockout, or add per-IP limits at Caddy? (owner: repo owner, blocks: nothing yet)

## Notes that must survive
- Repo config is bootstrapped without commands. Re-run `/repo-setup` once the first
  slice builds (adds allow rules, Stop hook, CI, branch protection).
- Slice 0 (walking skeleton) is on branch `feat/walking-skeleton`; full `dotnet format` and the Docker/Compose tests only run once `/repo-setup` adds CI and the sandbox exclusion.
