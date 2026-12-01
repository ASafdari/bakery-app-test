# Status

<!-- Injected into every session (and after compaction) by the SessionStart hook.
     Keep it under ~40 lines. Claude updates it when phase, decisions or next step
     change. -->

- **Phase:** build
- **State:** in progress (slice 0 PR awaiting push)
- **Feature:** Bakery pre-orders · spec `docs/spec.md` · design `docs/design.md`
- **Approvals:** Spec approved 2026-11-23 · UI approved 2026-12-01 · Design approved 2026-12-01 · Test report pending
- **Slice PRs:** none
- **Next step:** Finish slice 0 review, open its PR, then re-run `/repo-setup`.
- **Accepted risks:** one host, no backups, no telemetry export (design Q1, Q5, Q6).

## Open decisions
- QS-006 says lockout is "per account and IP"; Keycloak locks the account for every IP, so anyone can keep the shared shop account locked. Accept per-account lockout, or add per-IP limits at Caddy? (owner: repo owner, blocks: nothing yet)

## Notes that must survive
- Repo config is bootstrapped without commands. Re-run `/repo-setup` once the first
  slice builds (adds allow rules, Stop hook, CI, branch protection).
- Slice 0 (walking skeleton) is on branch `feat/walking-skeleton`; full `dotnet format` and the Docker/Compose tests only run once `/repo-setup` adds CI and the sandbox exclusion.
