#!/usr/bin/env bash
# Exports the iOS Xcode project with Windows Unity, uploads it as a private release and starts the TestFlight workflow.
# Usage: tools/ios/release.sh
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
UNITY="D:/Unity/Editors/6000.6.5f1/Editor/Unity.exe"
UUID_FILE="$LOCALAPPDATA/DragonKebab/Signing/profile-uuid.txt"
[ -f "$UUID_FILE" ] || { echo "Run tools/ios/bootstrap_signing.py first"; exit 1; }
BUILD="$(date -u +%s)"
mkdir -p "$ROOT/Artifacts/logs" "$ROOT/Artifacts/iOS"
"$UNITY" -batchmode -quit -buildTarget iOS -projectPath "$ROOT/game" -executeMethod DragonKebab.EditorTools.Builds.ExportIos \
  -appleTeamId YZHYVJAD32 -iosBuildNumber "$BUILD" -iosProfileId "$(cat "$UUID_FILE")" -logFile "$ROOT/Artifacts/logs/ios-export.log" \
  || { grep -E "error|\[iOS\]" "$ROOT/Artifacts/logs/ios-export.log" | sort -u | head -20; exit 1; }
test -f "$ROOT/Artifacts/iOS/DragonKebab/Info.plist"
grep -q ITSAppUsesNonExemptEncryption "$ROOT/Artifacts/iOS/DragonKebab/Info.plist" || { echo "Info.plist missing encryption flag"; exit 1; }
grep -q GADApplicationIdentifier "$ROOT/Artifacts/iOS/DragonKebab/Info.plist" || { echo "Info.plist missing GADApplicationIdentifier (AdMob would crash at launch)"; exit 1; }
grep -q Google-Mobile-Ads-SDK "$ROOT/Artifacts/iOS/DragonKebab/Podfile" 2>/dev/null || { echo "Podfile missing Google-Mobile-Ads-SDK"; exit 1; }
tar -czf "$ROOT/Artifacts/iOS/DragonKebab-Xcode.tgz" -C "$ROOT/Artifacts/iOS" DragonKebab
TAG="ios-$BUILD"
gh release create "$TAG" "$ROOT/Artifacts/iOS/DragonKebab-Xcode.tgz#DragonKebab-Xcode.tgz" -R taopato/dragon-kebab --prerelease \
  --target "$(git -C "$ROOT" rev-parse HEAD)" --notes "iOS Xcode export, build $BUILD"
gh workflow run ios-testflight.yml -R taopato/dragon-kebab -f source_tag="$TAG" -f build_number="$BUILD"
echo "TestFlight workflow started for build $BUILD ($TAG)"
