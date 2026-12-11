#!/usr/bin/env bash
# Runs on the macOS runner: installs the signing files, resolves CocoaPods, archives the Unity Xcode project,
# exports the App Store .ipa and uploads it to TestFlight. Nothing secret is written outside $RUNNER_TEMP and $HOME.
# Needs: PROJECT_DIR, BUNDLE_ID, TEAM_ID, ASC_KEY_ID, ASC_ISSUER_ID, ASC_KEY_P8_BASE64,
#        P12_BASE64, P12_PASSWORD, PROFILE_BASE64; UPLOAD=true|false (default true).
set -euo pipefail

for name in PROJECT_DIR BUNDLE_ID TEAM_ID ASC_KEY_ID ASC_ISSUER_ID ASC_KEY_P8_BASE64 P12_BASE64 P12_PASSWORD PROFILE_BASE64; do
  if [ -z "${!name:-}" ]; then echo "::error::$name is not set"; exit 1; fi
done
UPLOAD="${UPLOAD:-true}"
WORK="${RUNNER_TEMP:-/tmp}/dragon-kebab-ios"
mkdir -p "$WORK"

echo "== Xcode"
xcodebuild -version

echo "== Signing certificate"
KEYCHAIN="$WORK/signing.keychain-db"
KEYCHAIN_PASSWORD="$(uuidgen)"
security create-keychain -p "$KEYCHAIN_PASSWORD" "$KEYCHAIN"
security set-keychain-settings -lut 21600 "$KEYCHAIN"
security unlock-keychain -p "$KEYCHAIN_PASSWORD" "$KEYCHAIN"
printf '%s' "$P12_BASE64" | base64 -D > "$WORK/distribution.p12"
security import "$WORK/distribution.p12" -P "$P12_PASSWORD" -A -t cert -f pkcs12 -k "$KEYCHAIN"
rm -f "$WORK/distribution.p12"
security set-key-partition-list -S apple-tool:,apple: -s -k "$KEYCHAIN_PASSWORD" "$KEYCHAIN" > /dev/null
security list-keychains -d user -s "$KEYCHAIN" "$HOME/Library/Keychains/login.keychain-db"
if ! security find-identity -v -p codesigning "$KEYCHAIN" | tee "$WORK/identities.txt" | grep -Eq "[1-9][0-9]* valid identities found"; then
  echo "::error::No valid signing identity: check the .p12 (made with -legacy) and the Apple WWDR G3 intermediate certificate"
  cat "$WORK/identities.txt"; exit 1
fi

echo "== Provisioning profile"
printf '%s' "$PROFILE_BASE64" | base64 -D > "$WORK/profile.mobileprovision"
security cms -D -i "$WORK/profile.mobileprovision" > "$WORK/profile.plist"
PROFILE_UUID="$(/usr/libexec/PlistBuddy -c 'Print UUID' "$WORK/profile.plist")"
PROFILE_NAME="$(/usr/libexec/PlistBuddy -c 'Print Name' "$WORK/profile.plist")"
for dir in "$HOME/Library/MobileDevice/Provisioning Profiles" "$HOME/Library/Developer/Xcode/UserData/Provisioning Profiles"; do
  mkdir -p "$dir"
  cp "$WORK/profile.mobileprovision" "$dir/$PROFILE_UUID.mobileprovision"
done
echo "Profile: $PROFILE_NAME ($PROFILE_UUID)"

echo "== App Store Connect API key"
mkdir -p "$HOME/.appstoreconnect/private_keys"
KEY_PATH="$HOME/.appstoreconnect/private_keys/AuthKey_$ASC_KEY_ID.p8"
printf '%s' "$ASC_KEY_P8_BASE64" | base64 -D > "$KEY_PATH"

cd "$PROJECT_DIR"

echo "== CocoaPods"
if [ -f Podfile ]; then
  if ! grep -q "post_install" Podfile; then
    # Pod targets build without their own signing; the app's distribution identity signs what ships.
    {
      echo ""
      echo "post_install do |installer|"
      echo "  installer.pods_project.targets.each do |target|"
      echo "    target.build_configurations.each do |config|"
      echo "      config.build_settings['CODE_SIGNING_ALLOWED'] = 'NO'"
      echo "      config.build_settings['IPHONEOS_DEPLOYMENT_TARGET'] = '15.0'"
      echo "    end"
      echo "  end"
      echo "end"
    } >> Podfile
  else
    echo "::warning::Podfile already has a post_install hook; pod signing settings left unchanged"
  fi
  pod install --repo-update
fi
if [ -d Unity-iPhone.xcworkspace ]; then CONTAINER=(-workspace Unity-iPhone.xcworkspace); else CONTAINER=(-project Unity-iPhone.xcodeproj); fi

echo "== Archive"
ARCHIVE="$WORK/DragonKebab.xcarchive"
xcodebuild "${CONTAINER[@]}" -scheme Unity-iPhone -configuration Release -destination 'generic/platform=iOS' \
  -archivePath "$ARCHIVE" DEVELOPMENT_TEAM="$TEAM_ID" archive | tee "$WORK/archive.log" | grep -E "error:|warning: .*sign|ARCHIVE (SUCCEEDED|FAILED)" || true
if [ ! -d "$ARCHIVE" ]; then echo "::error::Archive failed; last lines:"; tail -n 60 "$WORK/archive.log"; exit 1; fi

echo "== Export .ipa"
cat > "$WORK/ExportOptions.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>method</key><string>app-store-connect</string>
  <key>teamID</key><string>$TEAM_ID</string>
  <key>signingStyle</key><string>manual</string>
  <key>signingCertificate</key><string>Apple Distribution</string>
  <key>provisioningProfiles</key>
  <dict><key>$BUNDLE_ID</key><string>$PROFILE_UUID</string></dict>
  <key>uploadSymbols</key><true/>
  <key>destination</key><string>export</string>
</dict>
</plist>
PLIST
xcodebuild -exportArchive -archivePath "$ARCHIVE" -exportOptionsPlist "$WORK/ExportOptions.plist" -exportPath "$WORK/export" | tail -n 20
IPA="$(ls "$WORK"/export/*.ipa | head -n 1)"
ls -lh "$IPA"

if [ "$UPLOAD" != "true" ]; then echo "Upload skipped"; exit 0; fi

echo "== Upload to TestFlight"
if xcrun altool --upload-app --type ios --file "$IPA" --apiKey "$ASC_KEY_ID" --apiIssuer "$ASC_ISSUER_ID"; then
  echo "Uploaded. App Store Connect processes the build in about 10-30 minutes, then it appears in TestFlight."
else
  echo "::warning::altool upload failed; trying xcodebuild export with destination=upload"
  /usr/libexec/PlistBuddy -c "Set :destination upload" "$WORK/ExportOptions.plist"
  xcodebuild -exportArchive -archivePath "$ARCHIVE" -exportOptionsPlist "$WORK/ExportOptions.plist" -exportPath "$WORK/upload" \
    -authenticationKeyPath "$KEY_PATH" -authenticationKeyID "$ASC_KEY_ID" -authenticationKeyIssuerID "$ASC_ISSUER_ID"
fi
