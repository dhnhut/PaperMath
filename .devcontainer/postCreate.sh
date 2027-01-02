#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."

echo "==> Enabling corepack and activating pnpm 12.5.1"
corepack enable
corepack prepare pnpm@12.5.1 --activate

echo "==> Tool versions"
node -v
pnpm -v
dotnet --version
az version
docker --version

if [ -f pnpm-workspace.yaml ]; then
  echo "==> Installing JS/TS workspace dependencies"
  pnpm install
fi

echo "==> Dev container ready"
