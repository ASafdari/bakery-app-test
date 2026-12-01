#!/usr/bin/env bash
# Stop hook: run this repo's fast gates before Claude ends a turn.
# Exit 2 sends Claude back with the failure on stderr.
# Exits 0 (lets Claude stop) when:
#   - nothing but Markdown and docs/ui/ changed since main (spec, ui-design and
#     design phases; docs/ui/ holds mockups and token sources, not app code)
#   - the tree is identical to the last passing run
#   - the tree is identical to the last failing run, i.e. Claude was already sent
#     back once and stopped again without changing anything (it is asking you
#     something or is stuck), so it can't loop
set -uo pipefail
cd "${CLAUDE_PROJECT_DIR:-.}" || exit 0
gitdir=$(git rev-parse --absolute-git-dir 2>/dev/null) || exit 0

GATES='./run_checks.sh'

base=$(git merge-base HEAD origin/main 2>/dev/null || git merge-base HEAD main 2>/dev/null || git rev-parse HEAD)
changed=$({ git diff --name-only "$base"; git ls-files -o --exclude-standard; } | sort -u)
printf '%s\n' "$changed" | grep -qvE '^$|\.md$|^docs/ui/' || exit 0

fp=$({ git rev-parse HEAD; git diff HEAD; git ls-files -o --exclude-standard -z | xargs -0 -r sha1sum; } | sha1sum | cut -d' ' -f1)
for s in ok fail; do
  [ "$(cat "$gitdir/claude-gates-$s" 2>/dev/null)" = "$fp" ] && exit 0
done

if out=$(bash -c "$GATES" 2>&1); then
  echo "$fp" >"$gitdir/claude-gates-ok"
  exit 0
fi
echo "$fp" >"$gitdir/claude-gates-fail"
{
  echo "Stop hook: gates failed ($GATES). Fix them before finishing."
  echo "If you are stopping to ask the user something, say that the gates are failing."
  printf '%s\n' "$out" | tail -n 60
} >&2
exit 2
