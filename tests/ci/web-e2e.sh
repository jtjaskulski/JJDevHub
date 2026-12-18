#!/usr/bin/env bash
set -euo pipefail

root=$(cd -- "$(dirname -- "$0")/../.." && pwd)
cd -- "$root"

fail() {
  echo "$1" >&2
  exit 1
}

workflow=.github/workflows/web-e2e.yml
if [[ ! -f $workflow ]]; then
  fail "brak ${workflow}"
fi

if ! grep -q 'name: web-e2e' "$workflow"; then
  fail "workflow nie nazywa joba web-e2e"
fi

if grep -q '^[[:space:]]*paths:' "$workflow"; then
  fail "web-e2e nie może filtrować paths"
fi

if ! grep -q -- '--grep-invert @live' "$workflow"; then
  fail "CI musi pomijać @live"
fi

if grep -q 'pull_request_target' "$workflow"; then
  fail "pull_request_target jest zabroniony"
fi

for name in develop release main; do
  file=".github/rulesets/${name}.json"
  if [[ ! -f $file ]]; then
    fail "brak ${file}"
  fi
  if ! grep -q '"context": "web-e2e"' "$file"; then
    fail "brak web-e2e w ${file}"
  fi
done

if [[ ! -d src/clients/web/e2e ]]; then
  printf 'no material\n'
  exit 0
fi

if [[ ! -f src/clients/web/e2e/public-lesson.spec.ts ]]; then
  fail "brak public-lesson.spec.ts"
fi

if [[ ! -f src/clients/web/playwright.config.ts ]]; then
  fail "brak playwright.config.ts"
fi
