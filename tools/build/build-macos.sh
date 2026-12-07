#!/usr/bin/env bash
# Builds "Builds/macOS/Heart of Tellur.app" (regenerates the VisualTest scene first). Adapted from The Pilgrim's Penance.
# Usage: tools/build/build-macos.sh [--test|--dev|--demo]   (close the Editor first: project lock)
#   --demo  the free demo (NUCLEO_DEMO; design/lanzamiento/demo.md) at "Builds/macOS-demo/Heart of Tellur Demo.app"
#           plus Builds/macOS-demo/HeartOfTellurDemo-macos.zip for itch.io
#   --test  builds Builds/macOS-test/Nucleo.app instead (never touches the app the developer may be playing)
#   --dev   a development player at Builds/macOS-perfdev/Nucleo.app (profiler markers; tools/qa/rendimiento.sh --perfil)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/MacOS/Unity}"
mkdir -p "$ROOT/Builds"
OUT=(); APPDIR="$ROOT/Builds/macOS/Heart of Tellur.app"
[[ "${1:-}" == "--test" ]] && { OUT=(-nucleoBuildOut "Builds/macOS-test/Nucleo.app"); APPDIR="$ROOT/Builds/macOS-test/Nucleo.app"; }
[[ "${1:-}" == "--demo" ]] && { OUT=(-nucleoDemo); APPDIR="$ROOT/Builds/macOS-demo/Heart of Tellur Demo.app"; }
[[ "${1:-}" == "--dev" ]] && { OUT=(-nucleoBuildOut "Builds/macOS-perfdev/Nucleo.app" -nucleoBuildDev); APPDIR="$ROOT/Builds/macOS-perfdev/Nucleo.app"; }
LOG="$ROOT/Builds/build-macos.log"
set +e
"$UNITY" -batchmode -nographics -projectPath "$ROOT" -buildTarget OSXUniversal \
  -executeMethod Nucleo.EditorTools.NucleoBuild.BuildMacOS ${OUT[@]+"${OUT[@]}"} -quit -logFile "$LOG"
CODE=$?
set -e
grep -E "\[NucleoBuild\]|error CS|Shader error|shader error" "$LOG" || true
# The test build is only for unattended QA runs: mark it as a background agent app (LSUIElement), so launching it never
# takes focus from the developer or shows in the Dock. The developer's own build (Builds/macOS) is left as a normal app.
if [[ $CODE -eq 0 && ( "${1:-}" == "--test" || "${1:-}" == "--dev" ) ]]; then
  PL="$APPDIR/Contents/Info.plist"
  /usr/libexec/PlistBuddy -c "Delete :LSUIElement" "$PL" >/dev/null 2>&1 || true
  /usr/libexec/PlistBuddy -c "Add :LSUIElement bool true" "$PL"
fi
if [[ $CODE -eq 0 && "${1:-}" == "--demo" ]]; then
  ZIP="$ROOT/Builds/macOS-demo/HeartOfTellurDemo-macos.zip"
  [[ -f "$ZIP" ]] && rm -f "${ZIP:?}"
  (cd "$ROOT/Builds/macOS-demo" && ditto -c -k --keepParent "Heart of Tellur Demo.app" "$ZIP")
  du -sh "$ZIP"
fi
[[ $CODE -eq 0 ]] && du -sh "$APPDIR"
exit $CODE
