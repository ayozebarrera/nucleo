#!/usr/bin/env bash
# Installs the Tellur Bluesky poster: copies bluesky_post.py, the schedule (production/press/bluesky/calendario.json) and
# its videos (production/press/bluesky/*.mp4, ignored by git: they must be there) to
# ~/Library/Application Support/TellurBluesky/ and loads the launchd agent com.capuastudios.tellur-bluesky (every 30 min,
# posts once a day from 20:00). The app password is Pilgrim's Keychain entry (service pilgrim-bluesky, same account).
# Re-running it updates the poster, the schedule and the videos; the posted-state file (calendario.posted.json) is kept.
# Usage: tools/social/instalar.sh [--no-load]
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
DEST="$HOME/Library/Application Support/TellurBluesky"
SRC="$ROOT/production/press/bluesky"
LABEL=com.capuastudios.tellur-bluesky
PL="$HOME/Library/LaunchAgents/$LABEL.plist"
LOAD=1; [[ "${1:-}" == "--no-load" ]] && LOAD=0
[[ -f "$SRC/calendario.json" ]] || { echo "no schedule at $SRC/calendario.json"; exit 1; }
missing=$(python3 -c 'import json,os,sys; s=json.load(open(sys.argv[1])); print(" ".join(e["video"] for e in s if not os.path.exists(os.path.join(sys.argv[2], e["video"]))))' "$SRC/calendario.json" "$SRC")
[[ -z "$missing" ]] || { echo "videos missing in $SRC: $missing"; exit 1; }
security find-generic-password -s pilgrim-bluesky -a capuastudios.bsky.social >/dev/null 2>&1 \
  || echo "warning: no Keychain entry (service pilgrim-bluesky, account capuastudios.bsky.social); posting will fail"
mkdir -p "$DEST/videos"
cp "$ROOT/tools/social/bluesky_post.py" "$DEST/bluesky_post.py"; chmod +x "$DEST/bluesky_post.py"
cp "$SRC/calendario.json" "$DEST/calendario.json"
cp "$SRC"/*.mp4 "$DEST/videos/"
python3 "$DEST/bluesky_post.py" --schedule "$DEST/calendario.json" --videos "$DEST/videos" --handle capuastudios.bsky.social --dry-run --all
mkdir -p "$HOME/Library/LaunchAgents"
sed "s|__HOME__|$HOME|g" "$ROOT/tools/social/$LABEL.plist" > "$PL"
plutil -lint "$PL"
if [[ $LOAD -eq 1 ]]; then
  launchctl bootout "gui/$(id -u)/$LABEL" 2>/dev/null || true
  launchctl bootstrap "gui/$(id -u)" "$PL"
  echo "loaded $LABEL (log: $DEST/log.txt)"
else
  echo "not loaded (--no-load): launchctl bootstrap gui/$(id -u) \"$PL\""
fi
