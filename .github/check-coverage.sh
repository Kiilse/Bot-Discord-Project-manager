#!/usr/bin/env bash
# Fails when line coverage of Bot.Core is below 80%, or when it cannot be read.
set -euo pipefail

minimum=0.80

# CI starts from a clean checkout. Locally, old reports pile up: read the most recent one.
# TestResults is set explicitly by the caller: its default location depends on the SDK version.
mkdir -p TestResults
report=$(find TestResults -name '*cobertura*.xml' -printf '%T@ %p\n' | sort -n | tail -1 | cut -d' ' -f2-)
if [[ -z "$report" ]]; then
  echo "No coverage report found." >&2
  exit 1
fi

rate=$(sed -nE 's/.*<package name="Bot\.Core" line-rate="([0-9.]+)".*/\1/p' "$report")
if [[ -z "$rate" ]]; then
  echo "Bot.Core not found in $report." >&2
  exit 1
fi

echo "Bot.Core line coverage: $rate (minimum: $minimum)"
awk -v rate="$rate" -v minimum="$minimum" 'BEGIN { exit !(rate >= minimum) }'
