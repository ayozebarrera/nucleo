#!/usr/bin/env bash
# Runs the EditMode test suite in batch mode and prints a summary. Usage: tools/qa/run-tests.sh  (close the Editor first)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/MacOS/Unity}"
mkdir -p "$ROOT/Builds"
RES="$ROOT/Builds/test-results-editmode.xml"; LOG="$ROOT/Builds/test-editmode.log"
set +e
"$UNITY" -batchmode -nographics -projectPath "$ROOT" -runTests -testPlatform EditMode -testResults "$RES" -logFile "$LOG"
CODE=$?
set -e
grep -E "error CS" "$LOG" | head -20 || true
if [[ -f "$RES" ]]; then
  grep -oE '<test-run [^>]*' "$RES" | grep -oE '(total|passed|failed|skipped)="[0-9]+"' | tr '\n' ' '; echo
  grep -B1 -A4 'result="Failed"' "$RES" | grep -E 'name=|message' | head -30 || true
fi
exit $CODE
