# bakery-app-test

Bakery pre-orders for one bakery: customers reserve bread for a pickup slot, staff work
the counter tablet, the owner runs an admin area. Phase and next step live in
`docs/STATUS.md`; spec `docs/spec.md`, design `docs/design.md`, ADRs `docs/adr/`,
approved UI `docs/ui/`.

## Commands
| Task | Command |
|---|---|
| Install | `dotnet restore Bakery.slnx -m:1` · `cd web && bun install` |
| Build | `dotnet build Bakery.slnx -m:1 -nodeReuse:false` · `cd web && bun run build` |
| Test: unit (.NET) | `dotnet run --project tests/<Project>.Tests --no-build` (one project) |
| Test: single .NET test | `dotnet run --project tests/Bakery.Api.Tests --no-build -- -method "*Rejects_a_request_without_a_token"` |
| Test: unit (web) | `cd web && bun run test` · one file: `bunx vitest run src/lib/server/auth.test.ts` |
| Test: integration (needs Docker) | `dotnet run --project tests/Bakery.Api.IntegrationTests` |
| Test: e2e (needs the Compose stack) | `cd web && E2E_BASE_URL=https://localhost bun run test:e2e` |
| Lint / type-check | `cd web && bun run check && bun run lint` · .NET analyzers run in the build |
| Regenerate the OpenAPI document | `UPDATE_OPENAPI=1 dotnet run --project tests/Bakery.Api.Tests --no-build` then `cd web && bun run gen:api` |
| Design tokens: regenerate | `python3 -I tools/tokens.py docs/ui/tokens.json --css web/src/lib/styles/tokens.css --mockup-css docs/ui/tokens.css --check` |
| Design tokens: verify (CI) | `python3 -I tools/tokens.py docs/ui/tokens.json --css web/src/lib/styles/tokens.css --mockup-css docs/ui/tokens.css --check --verify` |
| Start the stack (Docker) | `docker compose -f deploy/compose.yaml --env-file deploy/.env up -d --build` |
| Visual tests: web (pinned container) | `docker build -t bakery-visual -f tests/visual/Dockerfile tests/visual`, then `docker run --rm --shm-size=1g -v "$PWD":/work -w /work/web bakery-visual bun run test:visual` |
| Update web baselines | `docker run --rm --shm-size=1g -v "$PWD":/work -w /work/web bakery-visual bun run test:visual --update-snapshots` |
| Fast gates (Stop hook; no Docker) | `./run_checks.sh` |
| All gates (what CI runs) | `./run_checks.sh` then `dotnet run --project tests/Bakery.Api.IntegrationTests` then the visual-test row |
<!-- TODO: slice 1 decides how the visual container reaches a running app (webServer in playwright.config.ts). -->

Run the integration-test and `docker` commands each as their own Bash call: no `&&`,
`cd`, redirect or `$(...)`. Only then do they match `sandbox.excludedCommands` and run
outside the sandbox, where Docker is reachable.

Visual baselines are only ever rendered by the container rows above, never on the
host: host fonts and antialiasing differ from CI's. `test:visual` is
`playwright test --grep @visual`; the e2e row uses `--grep-invert @visual`.

## Boundaries
- `src/Bakery.<Module>/`: each module owns one Postgres schema and reaches other modules
  only through their public API class. No cross-schema table access.
- `web/`: the BFF owns schema `web_sessions` (SQL migrations in `web/migrations/`, applied
  by `src/Bakery.Migrator`). It never reads module schemas; it calls the API.
- Tokens stay in the BFF; the browser gets only the HttpOnly `bakery_session` cookie.

## Conventions that differ from the defaults
- SvelteKit 3: import shared code as `#lib/...ts` (package.json `imports`), env vars from
  `$app/env/private` declared in `web/src/env.ts`, hook types from `@sveltejs/kit/hooks`.
- TypeScript stays on 6.x: SvelteKit 3 needs its JavaScript compiler API, which 7 dropped.
- `src/Bakery.Api/openapi.json` is committed and checked by a test; the web client types
  (`web/src/lib/api/schema.d.ts`) are generated from it.

## Gotchas
- In the Claude Code sandbox `dotnet test`, multi-node MSBuild and full `dotnet format`
  fail with `SocketException (13)`: use `-m:1 -nodeReuse:false` and run test projects with
  `dotnet run --project ... --no-build`.
- Keycloak's admin console isn't exposed through Caddy; reach it over an SSH tunnel.

## Environments and deploy
- One host with Docker Compose (`deploy/compose.yaml`); copy `deploy/.env.example` to
  `deploy/.env`. Accepted risks: no backups, no telemetry export (design Q5, Q6).
- Migrations run in the `migrator` container before `api` and `web` start; never by hand.
<!-- TODO: production deploy and rollback procedure (redeploy previous image digests). -->

## Compact Instructions
When compacting, keep:
- the current SDLC phase and state, from `docs/STATUS.md`
- the paths of the spec, design and ADRs in use, and the AC/QS ids being worked on
- open decisions and unanswered questions, verbatim
- pending approval gates: what I must approve before the next step, and any
  approval I already gave in this session for a specific action
- the current branch, the PR link, and the last gate results (which commands
  passed or failed)
- changes I asked for that aren't done yet
Drop: file contents you can re-read, superseded plans, and exploratory dead ends.
