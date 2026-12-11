#!/usr/bin/env bash
# Usage: tools/play.sh <name> [--setup] [--nobuild] -- <game args...>
# Builds the Windows test player, runs it in portrait 540x1170 and writes shots/logs under Artifacts/.
set -e
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
UNITY="D:/Unity/Editors/6000.6.5f1/Editor/Unity.exe"
NAME="$1"; shift
SETUP=0; BUILD=1
while [ "$1" != "--" ] && [ -n "$1" ]; do
  case "$1" in --setup) SETUP=1;; --nobuild) BUILD=0;; esac; shift
done
shift || true
mkdir -p "$ROOT/Artifacts/logs" "$ROOT/Artifacts/shots/$NAME"
if [ $SETUP = 1 ]; then "$UNITY" -batchmode -quit -projectPath "$ROOT/game" -executeMethod DragonKebab.EditorTools.ProjectSetup.Run -logFile "$ROOT/Artifacts/logs/setup.log" || { grep -E "error CS" "$ROOT/Artifacts/logs/setup.log" | sort -u; exit 1; }; fi
if [ $BUILD = 1 ]; then "$UNITY" -batchmode -quit -projectPath "$ROOT/game" -executeMethod DragonKebab.EditorTools.Builds.BuildWindows -logFile "$ROOT/Artifacts/logs/build-win.log" || { grep -E "error CS" "$ROOT/Artifacts/logs/build-win.log" | sort -u; exit 1; }; fi
W="$(cygpath -w "$ROOT")"
ARGS=()
for a in "$@"; do ARGS+=("${a//@SHOTS@/$W\\Artifacts\\shots\\$NAME}"); done
timeout ${PLAY_TIMEOUT:-300} "$ROOT/Artifacts/Windows/DragonKebab.exe" -screen-width 540 -screen-height 1170 -screen-fullscreen 0 -logFile "$W\\Artifacts\\logs\\$NAME.log" --mute "${ARGS[@]}" || true
grep -E "\[Dev\]|Exception" "$ROOT/Artifacts/logs/$NAME.log" | sort | uniq -c | sort -rn | head -15
