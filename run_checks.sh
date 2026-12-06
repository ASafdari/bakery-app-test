#!/usr/bin/env bash
# Fast gates: build, lint, type-check, unit tests. No Docker. CI runs this plus the integration tests.
set -euo pipefail
cd "$(dirname "$0")"

echo "== design tokens"
python3 -I tools/tokens.py docs/ui/tokens.json --css web/src/lib/styles/tokens.css --mockup-css docs/ui/tokens.css --check --verify

echo "== .NET build"
# -m:1: MSBuild worker nodes talk over local sockets, which the Claude Code sandbox blocks.
dotnet build Bakery.slnx -m:1 -nodeReuse:false -warnaserror

echo "== .NET format"
if [ "${CI:-}" = "true" ]; then
  dotnet format Bakery.slnx --verify-no-changes --no-restore
else
  # Full `dotnet format` loads projects over a socket; locally only whitespace is checked here.
  dotnet format whitespace --folder --verify-no-changes --exclude web docs
fi

echo "== .NET unit tests"
for project in tests/Bakery.SharedKernel.Tests tests/Bakery.Catalog.Tests tests/Bakery.Ordering.Tests tests/Bakery.Scheduling.Tests tests/Bakery.Settings.Tests tests/Bakery.Api.Tests tests/Bakery.Migrator.Tests; do
  dotnet run --project "$project" --no-build -- -noColor
done

echo "== web"
cd web
bun install --frozen-lockfile
# The committed client types must match the committed OpenAPI document.
fresh_dir="$(mktemp -d)"
trap 'rm -rf "$fresh_dir"' EXIT
fresh="$fresh_dir/schema.d.ts"
bunx openapi-typescript ../src/Bakery.Api/openapi.json -o "$fresh" >/dev/null
if ! diff -q "$fresh" src/lib/api/schema.d.ts >/dev/null; then
  echo "web/src/lib/api/schema.d.ts is stale: run 'bun run gen:api' in web/" >&2
  exit 1
fi
bun run check
bun run lint
bun run test
bun run build
