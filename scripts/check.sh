#!/usr/bin/env bash
# Runs every check that a change must pass before a pull request.
# CI runs the same checks again. A step is skipped while its code does not exist.
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."

step() {
  echo "==> $*"
  "$@"
}

step pnpm lint
step pnpm typecheck
step pnpm test

if [ -f PaperMath.slnx ]; then
  step dotnet build
  step dotnet test --no-build
  step dotnet format --verify-no-changes --no-restore
fi

# End to end tests are slow, so they run only when the app itself changed.
has_e2e=$(node -p "Boolean(require('./package.json').scripts.e2e)")
if [ "$has_e2e" = true ]; then
  # No origin/main to compare with means we cannot tell, so run them.
  changed=$(git diff --name-only origin/main...HEAD 2>/dev/null || echo apps/unknown)
  changed+=$'\n'$(git status --porcelain | cut -c4-)
  if grep -qE '^"?(apps|src)/' <<<"$changed"; then
    step pnpm e2e
  else
    echo "==> pnpm e2e skipped: no change in apps/ or src/"
  fi
fi

echo "==> All checks passed"
