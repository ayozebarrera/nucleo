#!/usr/bin/env bash
# Gives a built Nucleo.app its own bundle identifier (derived from its full path) and re-signs it ad hoc, so that
# `open -n <app>` launches THIS build and never another worktree's copy: every build shares com.capuastudios.nucleo
# and LaunchServices may resolve the launch to whichever registered copy it prefers. Idempotent; safe to call before
# every launch. The developer's app (Builds/macOS/Heart of Tellur.app in the main checkout) keeps its normal identifier.
set -euo pipefail
APP="${1:?usage: identidad-unica.sh <Nucleo.app>}"
APP="$(cd "$APP" && pwd)"
PLIST="$APP/Contents/Info.plist"
[[ -f "$PLIST" ]] || { echo "no Info.plist in $APP" >&2; exit 1; }
case "$APP" in */nucleo/Builds/macOS/"Heart of Tellur.app") exit 0 ;; esac
WANT="com.capuastudios.nucleo.q$(printf '%s' "$APP" | shasum | cut -c1-10)"
HAVE="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$PLIST" 2>/dev/null || true)"
if [[ "$HAVE" != "$WANT" ]]; then
  /usr/libexec/PlistBuddy -c "Set :CFBundleIdentifier $WANT" "$PLIST"
  codesign --force --deep -s - "$APP" >/dev/null 2>&1 || true
  /System/Library/Frameworks/CoreServices.framework/Frameworks/LaunchServices.framework/Support/lsregister -f "$APP" >/dev/null 2>&1 || true
fi
