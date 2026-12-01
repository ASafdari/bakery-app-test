#!/usr/bin/env bash
# Runs the web visual tests (Playwright, tagged @visual) in the pinned container, the same
# way locally and in CI. Extra arguments go to Playwright, e.g. --update-snapshots.
set -euo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
docker build -q -t bakery-visual -f "$root/tests/visual/Dockerfile" "$root/tests/visual" >/dev/null
docker run --rm --shm-size=1g -v "$root":/work -w /work/web bakery-visual bun run test:visual "$@"
