#!/usr/bin/env bash
# Builds APK/AR_NISHON_OVCHISI.apk from the command line.
# Usage: ./build_apk.sh [/path/to/Unity]
# Default Unity paths: macOS Hub install or Linux Hub install of 2022.3.62f1 – pass your own path if different.
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
UNITY="${1:-}"
if [ -z "$UNITY" ]; then
  for c in "/Applications/Unity/Hub/Editor/2022.3.62f1/Unity.app/Contents/MacOS/Unity" "$HOME/Unity/Hub/Editor/2022.3.62f1/Editor/Unity"; do
    [ -x "$c" ] && UNITY="$c" && break
  done
fi
[ -z "$UNITY" ] && { echo "Pass the Unity executable path as the first argument."; exit 2; }
"$UNITY" -batchmode -quit -projectPath "$HERE" -buildTarget Android \
  -executeMethod ARTargetHunter.EditorTools.ProjectSetup.BuildFromCommandLine \
  -apkPath "$HERE/../APK/AR_NISHON_OVCHISI.apk" -logFile "$HERE/build.log"
echo "Done: $HERE/../APK/AR_NISHON_OVCHISI.apk (log: build.log)"
