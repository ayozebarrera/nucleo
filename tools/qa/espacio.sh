#!/usr/bin/env bash
# Disk guard (2026-12-02: 23 agent worktrees, ~1.5 GB each, filled the disk and stopped all work).
# Prints free space and every worktree with its size and whether its HEAD is already merged into main.
# Exit 1 when free space is below the minimum, so callers (pase.sh, agents) stop before Unity hits ENOSPC.
# It never deletes anything: removing a worktree is shown to the developer first.
# Usage: tools/qa/espacio.sh [--min-gb N]   (default 10)
set -uo pipefail
MIN=10
[[ "${1:-}" == "--min-gb" ]] && MIN="${2:?}"
MAIN="$(cd "$(git rev-parse --git-common-dir)/.." && pwd)"
FREE_KB=$(df -k / | awk 'NR==2{print $4}')
FREE_GB=$((FREE_KB / 1024 / 1024))
echo "Espacio libre: ${FREE_GB} GB (mínimo ${MIN} GB)"
n=0
while read -r path; do
  [[ "$path" == "$MAIN" ]] && continue
  n=$((n + 1))
  size=$(du -sh "$path" 2>/dev/null | cut -f1)
  head=$(git -C "$path" rev-parse HEAD 2>/dev/null)
  dirty=$(git -C "$path" status --porcelain -- . ':!Assets/Scenes' ':!ProjectSettings' ':!Assets/Settings' ':!Packages' 2>/dev/null | wc -l | tr -d ' ')
  if git -C "$MAIN" merge-base --is-ancestor "$head" main 2>/dev/null && [[ "$dirty" == 0 ]]; then st="fusionado, sin cambios (se puede quitar)"; else st="con trabajo pendiente ($dirty cambios)"; fi
  echo "  worktree $(basename "$path"): $size - $st"
done < <(git -C "$MAIN" worktree list --porcelain | awk '/^worktree /{print substr($0,10)}')
echo "Worktrees de agentes: $n (máximo recomendado 3)"
if (( FREE_GB < MIN )); then
  echo "FALLO: menos de ${MIN} GB libres. Parar y quitar worktrees fusionados (enseñando la lista al desarrollador)."
  exit 1
fi
